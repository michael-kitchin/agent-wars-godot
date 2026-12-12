using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Outcomes;

/// <summary>Decides knockouts and the end of the match at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: A pure function of plain facts. It ports the reference's end of turn outcome rules.</para>
/// <para>When to use: By <c>TurnLifecycle.FinishTurn</c>.</para>
/// <para>Expected outcome: The knockouts, the final places and the result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EndOfTurnRules
{
    /// <summary>Decides the outcome of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: A seat qualifies for a knockout by a lost home, no city hexes, or no home urban cells left. If every active seat qualifies nobody is knocked out and all are ranked. Otherwise the qualifying seats are knocked out and share a place. One seat left wins. Under the turn limit rule, reaching the limit ranks the rest.</para>
    /// <para>When to use: At the end of each turn.</para>
    /// <para>Expected outcome: The outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts of the active seats.</param>
    public static EndOfTurnOutcome Decide(EndOfTurnFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        GameLog.Debug("Deciding the outcome of turn {0} for {1} active seats", facts.TurnNumber, facts.Seats.Length);
        ImmutableArray<SeatFacts> active = facts.Seats;
        (SeatFacts Seat, ImmutableArray<SeatOutReason> Reasons)[] qualified =
            [.. active.Select(seat => (Seat: seat, Reasons: ReasonsFor(seat))).Where(row => !row.Reasons.IsEmpty)];
        bool limitReached = TurnLimitReached(facts);
        if (!active.IsEmpty && qualified.Length == active.Length)
        {
            ImmutableArray<SeatPlace> everyone = Rank(active, facts);
            return new EndOfTurnOutcome([], everyone, new MatchResult(limitReached ? GameEndReason.TurnLimit : GameEndReason.MutualElimination, SoleFirst(everyone)));
        }

        int place = active.Length - qualified.Length + 1;
        ImmutableArray<KnockoutDecision> knockouts = [.. qualified.Select(row => new KnockoutDecision(row.Seat.Seat, CreditedWith(row.Seat, active), row.Reasons, place))];
        ImmutableArray<SeatFacts> remaining = [.. active.Where(seat => qualified.All(row => row.Seat.Seat != seat.Seat))];
        if (remaining.Length == 1)
        {
            SeatId winner = remaining[0].Seat;
            return new EndOfTurnOutcome(knockouts, [new SeatPlace(winner, 1)], new MatchResult(GameEndReason.LastSideStanding, winner));
        }

        if (limitReached)
        {
            ImmutableArray<SeatPlace> ranked = Rank(remaining, facts);
            return new EndOfTurnOutcome(knockouts, ranked, new MatchResult(GameEndReason.TurnLimit, SoleFirst(ranked)));
        }

        return new EndOfTurnOutcome(knockouts, [], null);
    }

    /// <summary>Gives the sole seat in first place.</summary>
    /// <remarks>
    /// <para>Purpose: A tie for first means no winner.</para>
    /// <para>When to use: By <see cref="Decide"/> and <c>TurnLifecycle.EndByHost</c>.</para>
    /// <para>Expected outcome: The seat, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="places">The ranked seats.</param>
    public static SeatId? SoleFirst(ImmutableArray<SeatPlace> places)
    {
        GameLog.Trace("Looking for the sole winner among {0} places", places.Length);
        SeatPlace[] first = [.. places.Where(place => place.Place == 1)];
        return first.Length == 1 ? first[0].Seat : null;
    }

    /// <summary>Lists the knockout tests that hold for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Home lost, then no city hexes, then no home urban cells left.</para>
    /// <para>When to use: By <see cref="Decide"/>.</para>
    /// <para>Expected outcome: The reasons in that order, empty when none holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's facts.</param>
    private static ImmutableArray<SeatOutReason> ReasonsFor(SeatFacts seat)
    {
        ImmutableArray<SeatOutReason>.Builder reasons = ImmutableArray.CreateBuilder<SeatOutReason>();
        if (seat.HomeLost)
        {
            reasons.Add(SeatOutReason.HomeControl);
        }

        if (seat.CityHexes == 0)
        {
            reasons.Add(SeatOutReason.NoCityHexes);
        }

        if (seat.IntactHomeUrbanCells == 0)
        {
            reasons.Add(SeatOutReason.HomeCitiesDestroyed);
        }

        return reasons.ToImmutable();
    }

    /// <summary>Finds the active seat that holds most of a seat's home.</summary>
    /// <remarks>
    /// <para>Purpose: The other active seat with the most original home urban cells. A tie goes to the earlier seat, and no seat is credited when none holds any.</para>
    /// <para>When to use: By <see cref="Decide"/>.</para>
    /// <para>Expected outcome: The seat, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The knocked-out seat's facts.</param>
    /// <param name="active">The active seats in seat order.</param>
    private static SeatId? CreditedWith(SeatFacts victim, ImmutableArray<SeatFacts> active)
    {
        SeatId? best = null;
        int bestCount = 0;
        foreach (SeatFacts other in active.Where(seat => seat.Seat != victim.Seat))
        {
            int count = victim.HomeCityCellsHeldBy.GetValueOrDefault(other.Seat);
            if (count > bestCount)
            {
                best = other.Seat;
                bestCount = count;
            }
        }

        return best;
    }

    /// <summary>Ranks seats by their city hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ties share a place.</para>
    /// <para>When to use: By <see cref="Decide"/>.</para>
    /// <para>Expected outcome: The places in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats to rank.</param>
    /// <param name="facts">The facts that hold the city hexes.</param>
    private static ImmutableArray<SeatPlace> Rank(ImmutableArray<SeatFacts> seats, EndOfTurnFacts facts) =>
        CityHexes.Rank([.. seats.Select(seat => seat.Seat)], facts.Seats.ToImmutableDictionary(seat => seat.Seat, seat => seat.CityHexes));

    /// <summary>Tells whether the turn limit is reached.</summary>
    /// <remarks>
    /// <para>Purpose: Only under the limit rule, when the turn number reaches the limit.</para>
    /// <para>When to use: By <see cref="Decide"/>.</para>
    /// <para>Expected outcome: True at or after the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts.</param>
    private static bool TurnLimitReached(EndOfTurnFacts facts) =>
        facts.Victory.Rule == VictoryRule.MostCityHexesAtTurnLimit && facts.Victory.TurnLimit is { } limit && facts.TurnNumber >= limit;
}
