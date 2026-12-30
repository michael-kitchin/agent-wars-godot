using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Hosting;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Runner;

/// <summary>Makes the lobby that a dedicated host opens from its settings.</summary>
/// <remarks>
/// <para>Purpose: Turns the checked settings file into the content and the plan of a lobby, so that the host program has nothing to decide but when to open the door.</para>
/// <para>When to use: At startup, once the map's summary is known.</para>
/// <para>Expected outcome: A lobby with every seat as the file describes it, and a plan that builds the match with the file's options, commanders and stand-in.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class DedicatedLobby
{
    /// <summary>Makes the lobby of a new match.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat keeps the name and home that the file fixes, and an AI seat keeps its commander.</para>
    /// <para>When to use: When no match file is loaded.</para>
    /// <para>Expected outcome: A lobby that the person in control may start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options of the run.</param>
    /// <param name="summary">The summary of the map.</param>
    /// <param name="models">The shelf of the model service, or null when no seat has a model.</param>
    public static HostedLobby ForNew(RunnerOptions options, MapSummary summary, ModelShelf? models)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(summary);
        DedicatedSettings settings = (options.Dedicated ?? throw new ArgumentException("The options hold no dedicated settings.", nameof(options))).Settings;
        ImmutableArray<LobbySeatSpec> seats =
        [
            .. settings.Seats.Select(seat => seat.Kind == SeatKind.Human
                ? new LobbySeatSpec { Kind = LobbySeatKind.Human, FixedName = seat.Name, FixedHome = seat.Home, Home = seat.Home }
                : new LobbySeatSpec { Kind = LobbySeatKind.Ai, FixedName = null, FixedHome = seat.Home, CommanderName = seat.Name ?? "Commander", Model = seat.Commander.Model, Home = seat.Home }),
        ];
        MatchSettings match = MatchOpening.DefaultSettings with { Battles = settings.Battles, Humans = settings.Humans, SightCues = settings.SightCues, StepLosses = settings.StepLosses, Diplomacy = settings.Diplomacy };
        var content = new LobbyContent(summary, seats, LobbyContents.SettingsOf(match), true, false)
        {
            BattlesPicked = settings.BattlesPicked,
            FindMap = id => string.Equals(id, summary.Id, StringComparison.Ordinal) ? summary : null,
        };
        var plan = new HostedMatchPlan(id => PackFolders.Load(options, id), match, settings.Seed, options.MatchesFolder)
        {
            Models = models,
            TurnLimit = settings.Turns,
            StandIn = options.StandIn.SetupFor(options.StandInKey),
            CommanderFor = number => CommanderOf(settings, number),
            DoctrineFor = number => settings.Seats[number - 1].Commander.Doctrine,
            FullDetail = settings.FullDetail,
            Consult = settings.Consult,
        };
        return new HostedLobby(content, plan);
    }

    /// <summary>Makes the lobby of a saved match, with its map, options and seats fixed.</summary>
    /// <remarks>
    /// <para>Purpose: A restart plays the saved match on. Its active human seats are open to anyone, as the multiplayer document says for a loaded match.</para>
    /// <para>When to use: When <c>--load</c> names a match file that is not finished.</para>
    /// <para>Expected outcome: A lobby that the person in control may start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options of the run.</param>
    /// <param name="opened">The opened match file.</param>
    /// <param name="summary">The summary of the map.</param>
    /// <param name="models">The shelf of the model service, or null.</param>
    public static HostedLobby ForLoaded(RunnerOptions options, AgentWars.Host.Saving.OpenedMatch opened, MapSummary summary, ModelShelf? models)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(opened);
        DedicatedSettings settings = (options.Dedicated ?? throw new ArgumentException("The options hold no dedicated settings.", nameof(options))).Settings;
        ApiKey? key = RunnerOptions.TryReadKey(options.EnvironmentReader, out _);
        // Planning stays on: nobody on a dedicated host has commander controls, so nobody could press Start.
        HostedMatchPlan plan = HostedMatchPlan.ForLoaded(opened, _ => key, models) with
        {
            TurnLimit = settings.Turns == int.MaxValue ? int.MaxValue : opened.State.TurnNumber + settings.Turns - 1,
            StandIn = options.StandIn.SetupFor(options.StandInKey),
            MatchesFolder = options.MatchesFolder,
            FullDetail = settings.FullDetail,
            Consult = settings.Consult,
        };
        return new HostedLobby(LobbyContents.ForLoaded(opened.State, summary, true), plan);
    }

    /// <summary>Gives the commander of an AI seat, from the seat's number in the lobby.</summary>
    private static CommanderSetup? CommanderOf(DedicatedSettings settings, int number) =>
        number >= 1 && number <= settings.Seats.Length && settings.Seats[number - 1] is { Kind: SeatKind.Ai, Key: not null, Commander.Model: { } model } seat
            ? new CommanderSetup(seat.Key, model, seat.Commander.Effort, seat.Commander.Sort)
            : null;
}
