using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Commanders;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Diagnostics;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;

namespace AgentWars.Godot.Play;

/// <summary>What a load of a saved match needs from the client.</summary>
/// <remarks>
/// <para>Purpose: Groups the launch options, the models' shelf and the key that the client remembers, so the background load takes one value.</para>
/// <para>When to use: Made by the client for <c>load=</c> and for a load from the Load game flow.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Packs">The folder of the map packs.</param>
/// <param name="Options">The launch options, for the map load, the matches folder and the full-detail choice.</param>
/// <param name="Models">The shelf of the models, or null for none.</param>
/// <param name="Key">The key that the client remembers, or null for none.</param>
internal sealed record SavedMatchPlan(string Packs, MapLaunchOptions Options, ModelShelf? Models, ApiKey? Key)
{
    /// <summary>Gets the file to load.</summary>
    public required string File { get; init; }

    /// <summary>Gets the human seats to hand to the AI.</summary>
    public ImmutableArray<int> ToAi { get; init; } = [];

    /// <summary>Gets the AI seats to give back to a person.</summary>
    public ImmutableArray<int> ToHuman { get; init; } = [];
}

/// <summary>Loads a saved match for the client in the background.</summary>
/// <remarks>
/// <para>Purpose: Reads the file's header, loads the map that it names with its terrain, opens the file and starts the host's match around it. Planning stays off until the player presses Start, so no model is called before then.</para>
/// <para>When to use: By <c>GameClient</c> where it handles <c>match=</c>, on a worker.</para>
/// <para>Expected outcome: A started match with the commanders' cards seeded from the file. A refused file throws the host's exception, which <c>FailureTexts.ForLoad</c> turns into a sentence. The path is never logged.</para>
/// <para>Exceptions: <see cref="LoadSeatsException"/> for seat lists that leave more than one human seat, checked before the map is loaded, <see cref="MatchStorageException"/> for a file problem or a map that is not installed, <see cref="ArgumentException"/> for seats that do not fit, and <see cref="OperationCanceledException"/>.</para>
/// </remarks>
internal static class SavedMatchStarter
{
    /// <summary>Loads the match.</summary>
    /// <remarks>
    /// <para>Purpose: The whole background load.</para>
    /// <para>When to use: As the work of the client's start task.</para>
    /// <para>Expected outcome: A started match, or an exception.</para>
    /// <para>Exceptions: As the type's.</para>
    /// </remarks>
    /// <param name="plan">The plan.</param>
    /// <param name="gate">The gate of the engine.</param>
    /// <param name="step">Reports the step to the loading screen.</param>
    /// <param name="token">Cancels the load.</param>
    internal static async Task<Started> RunAsync(SavedMatchPlan plan, EngineGate gate, Action<string> step, CancellationToken token)
    {
        string file = plan.File;
        step("Reading the saved game");
        MatchFileHeader header = MatchFileInspector.Inspect(file);
        GameLog.Info("Loading a saved match on {0} at turn {1}", header.MapId, header.TurnNumber);
        if (SoloLoadSeats.Refusal(header, plan.ToAi, plan.ToHuman) is { } refusal)
        {
            throw new LoadSeatsException(refusal);
        }

        LoadedMap loaded = LoadMap(plan, header.MapId, gate, step, token);
        try
        {
            step("Opening the saved game");
            string matches = SavedMatch.FolderOf(plan.Options.Matches);
            ImmutableArray<SeatId> toAi = [.. plan.ToAi.Select(number => new SeatId(number))];
            ImmutableArray<SeatId> toHuman = [.. plan.ToHuman.Select(number => new SeatId(number))];
            var request = new MatchLoadRequest(file, matches, toAi, toHuman, id => string.Equals(id, loaded.Map.Profile.Id, StringComparison.Ordinal) ? loaded.Map : throw new KeyNotFoundException())
            {
                Autosaves = new AutosaveFolder(matches),
            };
            OpenedMatch opened = await SavedMatch.OpenAsync(request, token).ConfigureAwait(false);
            ImmutableArray<CommanderSeed> seeds = SeedsOf(opened.State, plan.Key);
            step("Starting the match");
            MatchSession session = await MatchSession.LoadAsync(new LocalMatchLoad(opened, _ => plan.Key, plan.Models, false) { FullDetail = plan.Options.FullDetail }, token).ConfigureAwait(false);
            return new Started(loaded, session, gate) { Seeds = seeds, Resumed = true };
        }
        catch
        {
            loaded.Pack.Dispose();
            throw;
        }
    }

    /// <summary>Makes the commanders' cards from the stored seats.</summary>
    /// <remarks>
    /// <para>Purpose: The cards show the stored model, effort and provider, and the key counts for a seat that has a model.</para>
    /// <para>When to use: After the file was opened.</para>
    /// <para>Expected outcome: One seed for each AI seat. A seat with no stored model gets the empty choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opened state, with the handed seats already changed.</param>
    /// <param name="key">The key that the client remembers, or null.</param>
    internal static ImmutableArray<CommanderSeed> SeedsOf(MatchState state, ApiKey? key) =>
    [
        .. state.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat =>
        {
            SeatCommander? commander = seat.Commander;
            bool hasModel = !string.IsNullOrWhiteSpace(commander?.ModelId);
            CommanderChoice choice = commander is null
                ? CommanderChoice.None with { Nickname = seat.Nickname ?? string.Empty }
                : new CommanderChoice(commander.ModelId, commander.Effort, commander.Sort, seat.Doctrine?.Choice ?? DoctrineChoice.Balanced, seat.Nickname ?? string.Empty) { HasKey = hasModel && key is not null };
            return new CommanderSeed(seat.Id, choice, hasModel ? key : null);
        }),
    ];

    /// <summary>Loads the map of a saved match with its terrain.</summary>
    /// <remarks>
    /// <para>Purpose: The header names the map, and a map that cannot be loaded must not show its folder to the player.</para>
    /// <para>When to use: Before the file is opened for writing.</para>
    /// <para>Expected outcome: The loaded map, which the caller disposes when a later step fails.</para>
    /// <para>Exceptions: A storage exception with the problem <see cref="MatchFileProblem.UnknownMap"/>, and an operation canceled exception.</para>
    /// </remarks>
    private static LoadedMap LoadMap(SavedMatchPlan plan, string mapId, EngineGate gate, Action<string> step, CancellationToken token)
    {
        try
        {
            return MapLoader.Load(plan.Packs, plan.Options with { MapId = mapId }, gate, token, proof: false, step: step) ?? throw new OperationCanceledException(token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException and not OutOfMemoryException)
        {
            // The loader's text names its pack folder, so only the type is logged and nothing is chained.
            var failure = new MatchStorageException(MatchFileMessages.For(MatchFileProblem.UnknownMap), MatchFileProblem.UnknownMap);
            GameLog.Error(failure, "The map of a saved match could not be loaded ({0})", exception.GetType().Name);
            throw failure;
        }
    }
}
