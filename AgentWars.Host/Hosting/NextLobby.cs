using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Hosting;

/// <summary>Makes the lobby of another match from the match that was just played.</summary>
/// <remarks>
/// <para>Purpose: After a match the same people gather again with the same map, the same seats and the same options, so the host only presses Start. The seats keep the numbers they had in the match, so a player's token and seat carry over unchanged.</para>
/// <para>When to use: By <see cref="HostedGame.NewMatchAsync"/>, from the checked start of the match that ended.</para>
/// <para>Expected outcome: A new match's lobby, never a loaded one. The seed is a new one, because the same seed would play the same game.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NextLobby
{
    /// <summary>Builds the next lobby.</summary>
    /// <remarks>
    /// <para>Purpose: See the class. A human seat starts open with its home preset, an AI seat keeps its commander name and model, and the plan keeps the host's way of building a match, with the commanders and doctrines found by the new seat numbers.</para>
    /// <para>When to use: Once for each new match.</para>
    /// <para>Expected outcome: The content and plan of the lobby. The host player's own seat is named in the content, so the host sits down again at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="played">The lobby that the last match started from.</param>
    /// <param name="start">The checked start of that match.</param>
    public static HostedLobby After(HostedLobby played, LobbyStart start)
    {
        ArgumentNullException.ThrowIfNull(played);
        ArgumentNullException.ThrowIfNull(start);
        LobbyContent old = played.Content;
        ImmutableArray<LobbySeatSpec> seats =
        [
            .. start.Seats.Select(seat => seat.Kind == LobbySeatKind.Human
                ? new LobbySeatSpec(LobbySeatKind.Human, Home: seat.HomeId)
                : new LobbySeatSpec(LobbySeatKind.Ai, null, null, seat.CommanderName, seat.Model, Home: seat.HomeId)),
        ];
        var map = string.Equals(old.Map.Id, start.MapId, StringComparison.Ordinal) ? old.Map : old.FindMap?.Invoke(start.MapId) ?? old.Map;
        LobbyStartSeat? host = start.Seats.FirstOrDefault(seat => seat.PlayerId is null && seat.Kind == LobbySeatKind.Human && !seat.Empty);
        var content = new LobbyContent(map, seats, start.Settings, false, false) { FindMap = old.FindMap, HostName = old.HostName, LocalSeat = host?.Number };
        ImmutableDictionary<int, LobbyStartSeat> bySeat = start.Seats.ToImmutableDictionary(seat => seat.Number);
        HostedMatchPlan plan = played.Plan;
        Func<int, CommanderSetup?> commanders = number => plan.Loaded is { } opened
            ? opened.State.Seats.FirstOrDefault(seat => seat.Id.Number == bySeat[number].Original) is { Kind: SeatKind.Ai, Commander: { } commander } seat
                ? new CommanderSetup(plan.KeyOf?.Invoke(seat.Id), commander.ModelId, commander.Effort, commander.Sort)
                : null
            : plan.CommanderFor?.Invoke(bySeat[number].Original);
        var next = new HostedMatchPlan(plan.LoadMap, plan.Settings, unchecked((plan.Seed * 1664525u) + 1013904223u), plan.MatchesFolder)
        {
            Models = plan.Models,
            AutoStartAi = plan.AutoStartAi,
            TurnLimit = plan.TurnLimit,
            StandIn = plan.StandIn,
            StandInFor = plan.StandInFor,
            CommanderFor = commanders,
            DoctrineFor = plan.DoctrineFor is { } doctrine ? number => doctrine(bySeat[number].Original) : null,
        };
        return new HostedLobby(content, next);
    }
}
