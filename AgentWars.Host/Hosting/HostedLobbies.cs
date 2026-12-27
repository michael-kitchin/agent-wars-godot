using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions.StandIns;

namespace AgentWars.Host.Hosting;

/// <summary>One seat of a lobby that a game opens for a new match.</summary>
/// <remarks>
/// <para>Purpose: Describes a seat in the host player's own words, so that the game need not see the lobby's internal types.</para>
/// <para>When to use: In <see cref="NewLobbyRequest.Seats"/>.</para>
/// <para>Expected outcome: A human seat starts open, with its home preset when one is named. An AI seat starts with its commander name and model.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsHuman">Whether the seat is for a person.</param>
/// <param name="Home">The home that the seat starts with, or null for none. A player may pick another.</param>
/// <param name="CommanderName">The name of an AI seat's commander, or empty.</param>
/// <param name="Model">The model of an AI seat's commander, or null for a scripted commander.</param>
/// <param name="Closed">Whether the seat starts closed, to be opened by the host player later.</param>
public sealed record NewLobbySeat(bool IsHuman, string? Home = null, string CommanderName = "", string? Model = null, bool Closed = false);

/// <summary>What a game needs to open the lobby of a new match on its own host.</summary>
/// <remarks>
/// <para>Purpose: Gives the game one public way into <see cref="HostedGame"/> for a new match, with the map, the seats, the options and the ways to load a map and to find the commanders.</para>
/// <para>When to use: By <see cref="HostedLobbies.BeginNew"/>.</para>
/// <para>Expected outcome: A lobby whose host player sits at a human seat of its own client.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record NewLobbyRequest
{
    /// <summary>The summary of the map that the lobby opens on.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the lobby which map to show and which homes its seats can pick.</para>
    /// <para>When to use: Set by the Godot client's hosted lobby start; read by <see cref="HostedLobbies.BeginNew"/> for the lobby's content.</para>
    /// <para>Expected outcome: The summary of an installed map; the host player may change the map later through <see cref="FindMap"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapSummary Map { get; init; }

    /// <summary>The seats of the lobby, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: Decides how many sides the match has and how each seat starts: open for a person, led by a commander, or closed.</para>
    /// <para>When to use: Set by the Godot client's hosted lobby start; read by <see cref="HostedLobbies.BeginNew"/>, which turns each into a lobby seat.</para>
    /// <para>Expected outcome: One entry for each seat, the first for seat 1; empty when the request only carries the host's choices for a saved match, which keeps its own seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<NewLobbySeat> Seats { get; init; }

    /// <summary>The match settings that the lobby shows and that the start builds on.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the lobby its options and the match its rules when it starts.</para>
    /// <para>When to use: Set by the Godot client's hosted lobby start from the new-game options; read by <see cref="HostedLobbies.BeginNew"/> for the lobby's options, its battle choice and the match plan.</para>
    /// <para>Expected outcome: The settings as the player chose them; the host player may change them in the lobby.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchSettings Settings { get; init; }

    /// <summary>The seed of the new match.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes every random draw of the match, so the same seed and choices replay the same match.</para>
    /// <para>When to use: Set by the Godot client's hosted lobby start; read by <see cref="HostedLobbies.BeginNew"/> for the match plan.</para>
    /// <para>Expected outcome: Any 32-bit number; the client draws it at random.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required uint Seed { get; init; }

    /// <summary>A function that loads a map by its ID when the match starts.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host build the match on the map that the lobby ended on, without knowing the pack folder.</para>
    /// <para>When to use: Set by the Godot client's hosted lobby start; read by <see cref="HostedLobbies.BeginNew"/> for the match plan, and by <see cref="HostedLobbies.BeginLoaded"/> for any map other than the saved one.</para>
    /// <para>Expected outcome: The loaded map; it throws when the map cannot be loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<string, GameMap> LoadMap { get; init; }

    /// <summary>A function that finds the summary of an installed map by its ID, for a map change in the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host player switch maps in the lobby, and the lobby refuse a map that is not installed.</para>
    /// <para>When to use: Set by the Godot client's hosted lobby start; read by <see cref="HostedLobbies.BeginNew"/> and <see cref="HostedLobbies.BeginLoaded"/> for the lobby's content.</para>
    /// <para>Expected outcome: The map's summary, or null when the map is not installed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<string, MapSummary?> FindMap { get; init; }

    /// <summary>The folder that the match file goes to.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test or a launch option keep match files out of the default folder.</para>
    /// <para>When to use: Set by the Godot client's hosted lobby start from its matches folder; read by <see cref="HostedLobbies.BeginNew"/> and <see cref="HostedLobbies.BeginLoaded"/> for the match plan.</para>
    /// <para>Expected outcome: A folder path; null means the default matches folder under the local application data folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? MatchesFolder { get; init; }

    /// <summary>The model shelf that model-led commanders call through, or null.</summary>
    public ModelShelf? Models { get; init; }

    /// <summary>Gives the commander of an AI seat by the seat's number, or null for a scripted one.</summary>
    public Func<int, CommanderSetup?>? CommanderFor { get; init; }

    /// <summary>Gives the doctrine of an AI seat by the seat's number, or null for the default.</summary>
    public Func<int, DoctrineChoice?>? DoctrineFor { get; init; }

    /// <summary>The stand-in commander that the host may give a dropped player's seat, or null for none.</summary>
    public StandInSetup? StandIn { get; init; }

    /// <summary>Gives the stand-in when the match is built, for a lobby that edits it, or null.</summary>
    public Func<StandInSetup?>? StandInFor { get; init; }

    /// <summary>The most turns to play.</summary>
    public int TurnLimit { get; init; } = int.MaxValue;

    /// <summary>Whether the match file keeps every prompt, reply and random draw.</summary>
    public bool FullDetail { get; init; }
}

/// <summary>Opens the lobby of a game that a player hosts from the game itself.</summary>
/// <remarks>
/// <para>Purpose: <see cref="HostedGame.BeginLobby"/> takes internal types, so this class is the public way in for the client: a new match from a request, or a saved match that was opened.</para>
/// <para>When to use: Once on a new <see cref="HostedGame"/>, before players join.</para>
/// <para>Expected outcome: The game holds a lobby. A second call throws, as the game's own method does.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when a lobby or a match exists already.</para>
/// </remarks>
public static class HostedLobbies
{
    /// <summary>Opens the lobby of a new match.</summary>
    /// <remarks>
    /// <para>Purpose: A player who hosts from the game picks the map, the seats and the options first.</para>
    /// <para>When to use: When the host player opens the multiplayer lobby.</para>
    /// <para>Expected outcome: The lobby is open for the host player's own client, and for others once the door is opened.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when a lobby or a match exists already.</para>
    /// </remarks>
    /// <param name="game">The game.</param>
    /// <param name="request">The new match.</param>
    public static void BeginNew(HostedGame game, NewLobbyRequest request)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(request);
        ImmutableArray<LobbySeatSpec> seats =
        [
            .. request.Seats.Select(seat => seat.Closed
                ? new LobbySeatSpec { Kind = LobbySeatKind.Closed }
                : seat.IsHuman
                    ? new LobbySeatSpec { Kind = LobbySeatKind.Human, Home = seat.Home }
                    : new LobbySeatSpec { Kind = LobbySeatKind.Ai, FixedName = null, FixedHome = null, CommanderName = seat.CommanderName, Model = seat.Model, Home = seat.Home }),
        ];
        var content = new LobbyContent(request.Map, seats, LobbyContents.SettingsOf(request.Settings), false, false)
        {
            FindMap = request.FindMap,
            BattlesPicked = request.Settings.Battles.WithHumans != HumanBattles.HumanAgainstAi,
        };
        var plan = new HostedMatchPlan(request.LoadMap, request.Settings, request.Seed, request.MatchesFolder)
        {
            Models = request.Models,
            TurnLimit = request.TurnLimit,
            StandIn = request.StandIn,
            StandInFor = request.StandInFor,
            CommanderFor = request.CommanderFor,
            DoctrineFor = request.DoctrineFor,
            FullDetail = request.FullDetail,
        };
        game.BeginLobby(new HostedLobby(content, plan));
    }

    /// <summary>Opens the lobby of a saved match that was opened.</summary>
    /// <remarks>
    /// <para>Purpose: The saved match's map, options and seats are fixed, its active human seats are open to anyone, and the host player may hand one to an AI. Planning starts off until the host player presses Start.</para>
    /// <para>When to use: When the host player loads a saved match from the multiplayer lobby.</para>
    /// <para>Expected outcome: The lobby is open. A finished match is refused with a sentence.</para>
    /// <para>Exceptions: <see cref="LobbyRefusedException"/> for a finished match. <see cref="InvalidOperationException"/> when a lobby or a match exists already.</para>
    /// </remarks>
    /// <param name="game">The game.</param>
    /// <param name="opened">The opened saved match.</param>
    /// <param name="summary">The summary of the saved match's map.</param>
    /// <param name="keyOf">Gives the key of an AI seat that a model leads, or null for none.</param>
    /// <param name="hostChoices">What the host player sets up beside the saved match, whose seats and settings are not used: the stand-in, and the maps, commanders and folder of the matches after it. Null for none.</param>
    public static void BeginLoaded(HostedGame game, OpenedMatch opened, MapSummary summary, Func<SeatId, ApiKey?>? keyOf, NewLobbyRequest? hostChoices)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(opened);
        ArgumentNullException.ThrowIfNull(summary);
        LobbyContent content = LobbyContents.ForLoaded(opened.State, summary, false) with { FindMap = hostChoices?.FindMap };
        // A load starts with planning off, as a solo load does, because the host player can press Start.
        HostedMatchPlan plan = HostedMatchPlan.ForLoaded(opened, keyOf, hostChoices?.Models) with { AutoStartAi = false };
        if (hostChoices is not null)
        {
            plan = plan with
            {
                LoadMap = id => string.Equals(id, summary.Id, StringComparison.Ordinal) ? opened.Map : hostChoices.LoadMap(id),
                MatchesFolder = hostChoices.MatchesFolder,
                CommanderFor = hostChoices.CommanderFor,
                DoctrineFor = hostChoices.DoctrineFor,
                StandIn = hostChoices.StandIn,
                StandInFor = hostChoices.StandInFor,
                FullDetail = hostChoices.FullDetail,
            };
        }

        game.BeginLobby(new HostedLobby(content, plan));
    }
}
