using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Commanders;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Hosting;

/// <summary>Builds the match that a checked lobby start asks for.</summary>
/// <remarks>
/// <para>Purpose: Turns the seats, homes, names and options that the players chose into a state, a match file and a session, with the same commander wiring as a match that a client starts alone. It changes nothing that players can see: no connection is touched until the build succeeded.</para>
/// <para>When to use: By <see cref="HostedGame"/>, when the person in control starts the match.</para>
/// <para>Expected outcome: A session that has not run, whose seats and options are those of the start.</para>
/// <para>Exceptions: Whatever the map loader, the match file or the session's construction throws. The caller returns to the lobby.</para>
/// </remarks>
internal static class MatchBuilder
{
    /// <summary>Builds the match of a start.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: Once for each start.</para>
    /// <para>Expected outcome: The session and its match file. On failure the file is closed again, and a saved match's file is left to its owner.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled, and whatever the parts throw.</para>
    /// </remarks>
    /// <param name="lobby">The lobby that started.</param>
    /// <param name="start">The checked start.</param>
    /// <param name="parts">What every match of the run shares.</param>
    /// <param name="cancellationToken">Cancels the build.</param>
    public static async Task<BuiltMatch> BuildAsync(HostedLobby lobby, LobbyStart start, MatchParts parts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lobby);
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(parts);
        GameLog.Debug("Building the hosted match on {0} with {1} seats", start.MapId, start.Seats.Length);
        return lobby.Plan.Loaded is { } opened
            ? await BuildLoadedAsync(lobby.Plan, opened, start, parts).ConfigureAwait(false)
            : await BuildNewAsync(lobby.Plan, start, parts, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Builds a new match.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="start">The start.</param>
    /// <param name="parts">The shared parts.</param>
    /// <param name="cancellationToken">Cancels the build.</param>
    private static async Task<BuiltMatch> BuildNewAsync(HostedMatchPlan plan, LobbyStart start, MatchParts parts, CancellationToken cancellationToken)
    {
        GameMap map = await Task.Run(() => plan.LoadMap(start.MapId), cancellationToken).ConfigureAwait(false);
        // A seat with no home takes one that no player picked, whatever its place in the order.
        ImmutableArray<string?> homes = HomeAssignment.Fill(map, [.. start.Seats.Select(seat => seat.HomeId)]);
        ImmutableArray<SeatRequest> requests = [.. start.Seats.Select((seat, index) => new SeatRequest(seat.Kind == LobbySeatKind.Human ? SeatKind.Human : SeatKind.Ai, homes[index],seat.Kind == LobbySeatKind.Ai ? plan.DoctrineFor?.Invoke(seat.Original) ?? DoctrineChoice.Balanced : DoctrineChoice.Balanced, Nickname: seat.Kind == LobbySeatKind.Human ? seat.Name : Nicknames.ForAiSeat(seat.CommanderName, string.Empty)))];
        SeatList seats = SeatList.Create(requests.Select(request => request.Kind));
        MatchSettings chosen = start.Settings.Setup?.Apply(plan.Settings) ?? plan.Settings;
        MatchSettings settings = chosen with
        {
            Humans = new HumanSettings(start.Settings.TurnTimerMinutes, start.Settings.PlayerDrops, start.Settings.PauseOnDisconnect, start.Settings.KnockedOutSee),
            Battles = chosen.Battles with { HumanBeatLimit = start.Settings.HumanBeatLimit, WithHumans = start.Settings.Battles },
            Diplomacy = chosen.Diplomacy with { KnockedOutMayMessage = start.Settings.KnockedOutMayMessage, RevealDirectMessages = start.Settings.RevealDirectMessages },
        };
        AgentWars.Host.Recording.FullDetail? detail = AgentWars.Host.Recording.FullDetail.When(plan.FullDetail);
        HostedMatch match = HostedMatch.Create(map, new MatchOpening(requests, settings, plan.Seed), AgentWars.Host.Recording.FullDetail.SourcesFor(detail));
        string folder = plan.MatchesFolder ?? MatchesFolder.Default();
        ImmutableArray<CommanderSetup?> setups = [.. start.Seats.Select(seat => seat.Kind == LobbySeatKind.Ai ? plan.CommanderFor?.Invoke(seat.Original) : null)];
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, map, cancellationToken, new AutosaveFolder(folder)).ConfigureAwait(false);
        try
        {
            return new BuiltMatch(Session(plan, start, parts, new Wiring(seats, match, setups, detail), database, []), database);
        }
        catch
        {
            await database.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Builds the match of a saved state, with the seats that the host gave to the AI.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="opened">The opened saved match, whose file the session writes to.</param>
    /// <param name="start">The start.</param>
    /// <param name="parts">The shared parts.</param>
    private static Task<BuiltMatch> BuildLoadedAsync(HostedMatchPlan plan, OpenedMatch opened, LobbyStart start, MatchParts parts)
    {
        ImmutableArray<SeatId> handed = [.. start.Seats.Where(seat => seat.HandedToAi).Select(seat => new SeatId(seat.Number))];
        MatchState state = handed.Aggregate(opened.State, SeatHandover.ToAi);
        SeatList seats = SeatList.Create(state.Seats.Select(seat => seat.Kind));
        ImmutableArray<CommanderSetup?> setups =
        [
            .. state.Seats.Select(seat => seat.Kind == SeatKind.Ai && seat.Commander is { } commander
                ? new CommanderSetup(plan.KeyOf?.Invoke(seat.Id), commander.ModelId, commander.Effort, commander.Sort)
                : null),
        ];
        AgentWars.Host.Recording.FullDetail? detail = AgentWars.Host.Recording.FullDetail.When(plan.FullDetail);
        var match = new HostedMatch(opened.Map, state, AgentWars.Host.Recording.FullDetail.SourcesFor(detail));
        LoadedBirths.Seed(match, opened);
        return Task.FromResult(new BuiltMatch(Session(plan, start, parts, new Wiring(seats, match, setups, detail), opened.Database, [.. handed, .. opened.Handed]), opened.Database));
    }

    /// <summary>What the two builders hand to the session.</summary>
    /// <param name="Seats">The seats.</param>
    /// <param name="Match">The match.</param>
    /// <param name="Setups">The commander set-ups.</param>
    /// <param name="Detail">The full-detail choice, or null. The match draws from its sources, so one choice serves both.</param>
    private sealed record Wiring(SeatList Seats, HostedMatch Match, ImmutableArray<CommanderSetup?> Setups, AgentWars.Host.Recording.FullDetail? Detail);

    /// <summary>Makes the session around a match.</summary>
    /// <remarks>
    /// <para>Purpose: The part that new and saved matches share: the commanders, the host's seat, the empty seats and the way back.</para>
    /// <para>When to use: By the two builders.</para>
    /// <para>Expected outcome: A session that has not run.</para>
    /// <para>Exceptions: Whatever the commander wiring throws.</para>
    /// </remarks>
    /// <param name="plan">The plan.</param>
    /// <param name="start">The start.</param>
    /// <param name="parts">The shared parts.</param>
    /// <param name="wiring">The seats, the match, the commander set-ups and the full-detail choice.</param>
    /// <param name="database">The match file.</param>
    /// <param name="handed">The seats that were handed to the AI.</param>
    private static HostSession Session(HostedMatchPlan plan, LobbyStart start, MatchParts parts, Wiring wiring, MatchDatabase database, ImmutableArray<SeatId> handed)
    {
        (SeatList seats, HostedMatch match, ImmutableArray<CommanderSetup?> setups, AgentWars.Host.Recording.FullDetail? detail) = wiring;
        var board = new CommanderStatusBoard(parts.News, parts.Time) { LogsFailures = parts.Dedicated };
        var request = new LocalMatchRequest([], plan.Seed, null) { Commanders = setups, Models = plan.Models, AutoStartAi = plan.AutoStartAi, Consult = plan.Consult };
        LobbyStartSeat? host = parts.Dedicated ? null : start.Seats.FirstOrDefault(seat => seat.PlayerId is null && seat.Kind == LobbySeatKind.Human && !seat.Empty);
        var options = new SessionOptions(plan.TurnLimit, LocalSessions.LedSeats(request, seats, board), WaitsForObserver: !parts.Dedicated)
        {
            Time = parts.Time,
            HostSeat = host is null ? null : new SeatId(host.Number),
            Dedicated = parts.Dedicated,
            Players = parts.Players,
            Commanders = LocalSessions.CommanderOptionsOf(request, seats, board),
            IsLoaded = start.Loaded,
            HandedSeats = handed,
            EmptySeats = [.. start.Seats.Where(seat => seat.Empty).Select(seat => new SeatId(seat.Number))],
            StandIn = plan.StandInFor?.Invoke() ?? plan.StandIn,
            Handback = parts.Handback,
            StopReason = parts.StopReason,
            Detail = detail,
        };
        return new HostSession(seats, options, MatchRunner.CreateCommanderPool(), match, database);
    }
}
