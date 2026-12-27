using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Hosting;

/// <summary>Makes the lobby of another match from the match that was just played.</summary>
/// <remarks>
/// <para>Purpose: After a match the same people gather again with the same map, the same seats and the same options, so the host only presses Start. The seats keep the numbers they had in that lobby, with the closed ones, so that what the host chose for a seat, and a typed key, stays with it, and a closed seat can be opened again.</para>
/// <para>When to use: By <see cref="HostedGame.NewMatchAsync"/>, from the checked start of the match that ended.</para>
/// <para>Expected outcome: A new match's lobby, never a loaded one. The seed is a new one, because the same seed would play the same game.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NextLobby
{
    /// <summary>Builds the next lobby.</summary>
    /// <remarks>
    /// <para>Purpose: See the class. A human seat starts open with its home preset, an AI seat keeps its commander name and model, and the plan keeps the host's way of building a match, with the commanders and doctrines found by the same seat numbers.</para>
    /// <para>When to use: Once for each new match.</para>
    /// <para>Expected outcome: The content and plan of the lobby. The host player's own seat is named in the content, so the host sits down again at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="last">The lobby that the last match started from.</param>
    /// <param name="start">The checked start of that match.</param>
    public static HostedLobby After(HostedLobby last, LobbyStart start)
    {
        ArgumentNullException.ThrowIfNull(last);
        ArgumentNullException.ThrowIfNull(start);
        LobbyContent old = last.Content;
        ImmutableDictionary<int, LobbyStartSeat> played = start.Seats.ToImmutableDictionary(seat => seat.Original);
        int total = Math.Max(old.Seats.Length, start.Seats.Max(seat => seat.Original));
        ImmutableArray<LobbySeatSpec> seats =
        [
            .. Enumerable.Range(1, total).Select(number => !played.TryGetValue(number, out LobbyStartSeat? seat)
                ? new LobbySeatSpec { Kind = LobbySeatKind.Closed }
                : seat.Kind == LobbySeatKind.Human
                    ? new LobbySeatSpec { Kind = LobbySeatKind.Human, Home = seat.HomeId }
                    : new LobbySeatSpec { Kind = LobbySeatKind.Ai, FixedName = null, FixedHome = null, CommanderName = seat.CommanderName, Model = seat.Model, Home = seat.HomeId }),
        ];
        var map = string.Equals(old.Map.Id, start.MapId, StringComparison.Ordinal) ? old.Map : old.FindMap?.Invoke(start.MapId) ?? old.Map;
        LobbyStartSeat? host = start.Seats.FirstOrDefault(seat => seat.PlayerId is null && seat.Kind == LobbySeatKind.Human && !seat.Empty);
        var content = new LobbyContent(map, seats, start.Settings, false, false) { FindMap = old.FindMap, HostName = old.HostName, LocalSeat = host?.Original, BattlesPicked = start.BattlesPicked };
        HostedMatchPlan plan = last.Plan;
        var next = new HostedMatchPlan(plan.LoadMap, plan.Settings, unchecked((plan.Seed * 1664525u) + 1013904223u), plan.MatchesFolder)
        {
            Models = plan.Models,
            // A loaded match starts with planning off, which the match after it, a new one, does not inherit.
            AutoStartAi = plan.Loaded is not null || plan.AutoStartAi,
            TurnLimit = plan.TurnLimit,
            StandIn = plan.StandIn,
            StandInFor = plan.StandInFor,
            CommanderFor = plan.Loaded is { } opened ? number => SavedOrChosen(plan, opened, number) : plan.CommanderFor,
            DoctrineFor = plan.DoctrineFor,
        };
        return new HostedLobby(content, next);
    }

    /// <summary>Finds the commander of an AI seat after a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: A saved match brings its own commanders, and the host player may choose another one in the lobby that follows it.</para>
    /// <para>When to use: When the next match is built.</para>
    /// <para>Expected outcome: The model that the host player chose, or the commander that the saved match had, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">The plan of the saved match.</param>
    /// <param name="opened">The saved match.</param>
    /// <param name="number">The seat's number in the lobby.</param>
    private static CommanderSetup? SavedOrChosen(HostedMatchPlan plan, OpenedMatch opened, int number) =>
        plan.CommanderFor?.Invoke(number) is { ModelId: not null } chosen ? chosen
        : opened.State.Seats.FirstOrDefault(seat => seat.Id.Number == number) is { Kind: SeatKind.Ai, Commander: { } commander } saved
            ? new CommanderSetup(plan.KeyOf?.Invoke(saved.Id), commander.ModelId, commander.Effort, commander.Sort)
            : null;
}
