using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Tests.Board;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Builds finished views for the result tests.</summary>
/// <remarks>
/// <para>Purpose: The result line tests and the standings tests share one way to make a finished match of three AI seats.</para>
/// <para>When to use: By the tests of <see cref="AgentWars.Presentation.Panels.MatchResults"/> and the standings.</para>
/// <para>Expected outcome: A view with a result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FinishedViews
{
    /// <summary>Builds a finished match of three AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The places, knockouts and counts are set by the caller.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A view with a result, the sides named Side1 to Side3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="reason">Why the match ended.</param>
    /// <param name="places">The place of each seat, in seat order.</param>
    /// <param name="knockouts">The knockout of each seat, in seat order, with null for a seat still in.</param>
    /// <param name="counts">The city hexes of each seat.</param>
    public static MatchView Of(GameMap map, GameEndReason reason, int[] places, SeatKnockout?[] knockouts, int[] counts)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai), 1);
        ImmutableArray<SeatSummary> seats = [.. view.Seats.Select((seat, at) => seat with { Place = places[at], Knockout = knockouts[at], Nickname = "Side" + (at + 1) })];
        SeatId? winner = places.Count(place => place == 1) == 1 ? seats[Array.IndexOf(places, 1)].Id : null;
        return view with
        {
            Seats = seats,
            TurnNumber = 12,
            Result = new MatchResult(reason, winner),
            CityCounts = [.. seats.Select((seat, at) => new SeatCityCount(seat.Id, counts[at]))],
        };
    }
}
