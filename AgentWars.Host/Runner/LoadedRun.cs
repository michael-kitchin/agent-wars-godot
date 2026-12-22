using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Commanders;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Runner;

/// <summary>Opens a saved match for the console's local and host modes.</summary>
/// <remarks>
/// <para>Purpose: Joins what a load of the console needs after the command line is parsed: the file, the seats' new kinds, the model options counted against them, the key, the log lines and the session.</para>
/// <para>When to use: By the local and host modes when <see cref="RunnerOptions.Load"/> is set.</para>
/// <para>Expected outcome: A <see cref="LoadedParts"/>, or a <see cref="LoadRefusedException"/> with one sentence for a problem of the file, of a seat list or of a model list. No path, key or nickname reaches a log line or a message.</para>
/// <para>Exceptions: <see cref="LoadRefusedException"/>, <see cref="MatchStorageException"/> for a failure of the disk, and <see cref="OperationCanceledException"/>.</para>
/// </remarks>
internal static class LoadedRun
{
    /// <summary>Opens the file and makes the session, or finds that the match is finished.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where a load of the console is put together.</para>
    /// <para>When to use: Once per run, before any client is attached.</para>
    /// <para>Expected outcome: The parts. For a finished match its session is null, and the result and "The match is finished and cannot be played on" are logged.</para>
    /// <para>Exceptions: As the class describes.</para>
    /// </remarks>
    /// <param name="options">The options, with <see cref="RunnerOptions.Load"/> set.</param>
    /// <param name="cancellationToken">Cancels the load.</param>
    public static async Task<LoadedParts> OpenAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        LoadOptions load = options.Load ?? throw new ArgumentException("The options hold no load.", nameof(options));
        OpenedMatch opened = await OpenFileAsync(options, load, cancellationToken).ConfigureAwait(false);
        try
        {
            MatchState state = opened.State;
            SeatList seats = SeatList.Create(state.Seats.Select(seat => seat.Kind));
            if (state.Phase == MatchPhase.Ended)
            {
                GameLog.Info("The match ended on turn {0}: {1}", state.TurnNumber, state.Result?.Reason);
                GameLog.Info("The match is finished and cannot be played on");
                return new LoadedParts(opened, seats, null, null, null);
            }

            ModelOptions ai = ModelsFor(load, seats);
            bool named = ai.UsesModel;
            state = WithEffectiveCommanders(state, ai);
            ApiKey? key = null;
            string? keyProblem = null;
            if (state.Seats.Any(seat => seat.Kind == SeatKind.Ai && seat.Commander?.ModelId is not null))
            {
                key = RunnerOptions.TryReadKey(options.EnvironmentReader, out keyProblem);
                if (key is null && named)
                {
                    throw new LoadRefusedException($"A model is named, so the environment variable {RunnerOptions.KeyVariable} must hold an OpenRouter key.");
                }
            }

            Dictionary<SeatId, CommanderSetup> setups = state.Seats
                .Where(seat => seat.Kind == SeatKind.Ai && seat.Commander?.ModelId is not null)
                .ToDictionary(seat => seat.Id, seat => new CommanderSetup(key, seat.Commander!.ModelId, seat.Commander.Effort, seat.Commander.Sort));
            LogSeats(state, ai, key is not null, keyProblem);
            ModelWiring wiring = await ModelWiring.CreateLoadedAsync(setups, ai.Consult, options.ModelServiceAddress, cancellationToken, options.StandInKey).ConfigureAwait(false);
            try
            {
                AgentWars.Host.Recording.FullDetail? detail = AgentWars.Host.Recording.FullDetail.When(options.FullDetail);
                var match = new HostedMatch(opened.Map, state, AgentWars.Host.Recording.FullDetail.SourcesFor(detail));
                LoadedBirths.Seed(match, opened);
                SeatId? host = state.Seats.FirstOrDefault(seat => seat.Kind == SeatKind.Human && seat.IsActive)?.Id;
                var commanders = new CommanderOptions { Calls = wiring.Calls, Setups = wiring.Setups, Board = wiring.Board };
                int limit = state.TurnNumber + options.Turns - 1;
                var session = new HostSession(seats, new SessionOptions(limit, wiring.Led) { HostSeat = host, Commanders = commanders, StandIn = options.StandIn.SetupFor(options.StandInKey), IsLoaded = true, HandedSeats = opened.Handed, Detail = detail }, MatchRunner.CreateCommanderPool(), match, opened.Database);
                GameLog.Info("Loaded the match at turn {0}", state.TurnNumber);
                GameLog.Info("Match database: {0}", opened.Database.FilePath);
                return new LoadedParts(opened, seats, wiring, session, match);
            }
            catch
            {
                wiring.Dispose();
                throw;
            }
        }
        catch
        {
            await opened.DiscardAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Logs how a played match ended, and whether the run only stopped.</summary>
    /// <remarks>
    /// <para>Purpose: A run that stops at its turn limit leaves the match open, and the player needs to know that <c>--load</c> continues it.</para>
    /// <para>When to use: After the session of a load returned.</para>
    /// <para>Expected outcome: One more line when the host ended the match at the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match after the run.</param>
    public static void LogEnd(HostedMatch match)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (match.State.Result?.Reason == GameEndReason.EndedByHuman)
        {
            GameLog.Info("The match is not finished. --load continues it");
        }
    }

    /// <summary>Opens the file that the options name.</summary>
    /// <remarks>
    /// <para>Purpose: Turns every refusal into one sentence for the console.</para>
    /// <para>When to use: As the first step of a load.</para>
    /// <para>Expected outcome: The opened match.</para>
    /// <para>Exceptions: A refused load, and a storage exception without a problem.</para>
    /// </remarks>
    internal static async Task<OpenedMatch> OpenFileAsync(RunnerOptions options, LoadOptions load, CancellationToken cancellationToken)
    {
        try
        {
            return await SavedMatch.OpenAsync(new MatchLoadRequest(load.File, MatchesFolder.For(options), load.AiSeats, load.HumanSeats, id => PackFolders.Load(options, id)), cancellationToken).ConfigureAwait(false);
        }
        catch (MatchStorageException exception) when (exception.Problem is { } problem)
        {
            throw new LoadRefusedException(MatchFileMessages.For(problem));
        }
        catch (ArgumentException exception)
        {
            throw new LoadRefusedException("--ai-seats or --human-seats names a seat that cannot change hands: " + exception.Message.Split(" (Parameter", 2)[0]);
        }
    }

    /// <summary>Reads the model options of a load.</summary>
    /// <remarks>
    /// <para>Purpose: How many entries they need is known only after the file was read and seats changed hands.</para>
    /// <para>When to use: After the seats are known.</para>
    /// <para>Expected outcome: The options for the AI seats of the loaded match.</para>
    /// <para>Exceptions: A refused load for a list that does not fit.</para>
    /// </remarks>
    private static ModelOptions ModelsFor(LoadOptions load, SeatList seats)
    {
        try
        {
            return ModelOptions.Parse(load.ModelValues, seats.Seats.Count(seat => seat.Kind == SeatKind.Ai));
        }
        catch (FormatException exception)
        {
            throw new LoadRefusedException(exception.Message);
        }
    }

    /// <summary>Settles who leads each AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A model option replaces what the file holds, and without one the stored setting stays.</para>
    /// <para>When to use: Before the setups are made.</para>
    /// <para>Expected outcome: The state with the settings that this run uses and writes back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState WithEffectiveCommanders(MatchState state, ModelOptions ai)
    {
        int index = 0;
        ImmutableArray<MatchSeat>.Builder seats = ImmutableArray.CreateBuilder<MatchSeat>(state.Seats.Length);
        foreach (MatchSeat seat in state.Seats)
        {
            if (seat.Kind != SeatKind.Ai)
            {
                seats.Add(seat);
                continue;
            }

            bool modelsGiven = !ai.Models.IsDefaultOrEmpty;
            SeatCommander? stored = seat.Commander;
            string? model = modelsGiven ? ai.Models[index] : stored?.ModelId;
            SeatCommander? effective = model is null && (modelsGiven || stored is null)
                ? null
                : new SeatCommander(
                    model,
                    ai.Efforts.IsDefaultOrEmpty ? stored?.Effort : ai.Efforts[index],
                    ai.Sorts.IsDefaultOrEmpty ? stored?.Sort ?? ProviderSort.Throughput : ai.Sorts[index]);
            seats.Add(seat with { Commander = effective });
            index++;
        }

        return state with { Seats = seats.MoveToImmutable() };
    }

    /// <summary>Says in the log who leads each AI seat and why.</summary>
    /// <remarks>
    /// <para>Purpose: A player must see that a stored model is not used because the key is missing.</para>
    /// <para>When to use: Once for each load.</para>
    /// <para>Expected outcome: One line for each AI seat, and one more for a seat that a person held. Never the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void LogSeats(MatchState state, ModelOptions ai, bool hasKey, string? keyProblem)
    {
        bool overridden = !ai.Models.IsDefaultOrEmpty;
        foreach (MatchSeat seat in state.Seats.Where(seat => seat.Kind == SeatKind.Ai))
        {
            string? model = seat.Commander?.ModelId;
            if (model is not null && hasKey)
            {
                GameLog.Info("{0} will be led by the model {1}, as {2} says", seat.Id, model, overridden ? "--ai-models" : "the match file");
            }
            else if (model is not null)
            {
                GameLog.Info("{0} will be led by a scripted commander: the match names the model {1}, but {2} {3}", seat.Id, model, RunnerOptions.KeyVariable, keyProblem);
            }
            else if (overridden)
            {
                GameLog.Info("{0} will be led by a scripted commander, as --ai-models says", seat.Id);
            }
            else
            {
                GameLog.Info("{0} will be led by a scripted commander", seat.Id);
            }

            if (seat.FormerPlayer is not null && seat.IsActive)
            {
                GameLog.Info("{0} was played by a person before. --human-seats {1} gives it back", seat.Id, seat.Id.Number);
            }
        }
    }
}
