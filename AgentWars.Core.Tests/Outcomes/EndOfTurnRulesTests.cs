using System.Collections.Immutable;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Outcomes;

/// <summary>Tests the end of turn rules.</summary>
/// <remarks>
/// <para>Purpose: Ports the sixteen cases of the reference's end of turn outcome rules test, and adds a six seat case.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EndOfTurnRulesTests
{
    /// <summary>The limit rule with a limit of 30.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's global setup.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly VictorySettings Limit = new(VictoryRule.MostCityHexesAtTurnLimit, 30);

    /// <summary>The deathmatch rule.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's regional setup.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly VictorySettings Deathmatch = new(VictoryRule.LastSideStanding, null);

    /// <summary>Makes the facts of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Defaults to a home that stands, one city hex, one intact cell, and no cells held by anyone.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SeatFacts Seat(int number, bool homeLost = false, int cities = 1, int intact = 1, params (int Seat, int Cells)[] held) =>
        new(new SeatId(number), homeLost, cities, intact, held.ToImmutableDictionary(entry => new SeatId(entry.Seat), entry => entry.Cells));

    /// <summary>Decides the outcome of the given seats.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the seats in facts for a turn and a rule.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static EndOfTurnOutcome Decide(SeatFacts[] seats, int turn = 1, VictorySettings? victory = null) =>
        EndOfTurnRules.Decide(new EndOfTurnFacts(turn, victory ?? Limit, [.. seats]));

    /// <summary>Gives the place of a seat in an outcome.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the final places.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The place, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int? PlaceOf(EndOfTurnOutcome outcome, int seat) => outcome.FinalPlaces.FirstOrDefault(place => place.Seat == new SeatId(seat))?.Place;

    /// <summary>One of four seats loses its home to an earlier seat and shares last place.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 4 out by seat 2 in place 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneOfFourLosesItsHomeToAnEarlierSeat()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1), Seat(2), Seat(3), Seat(4, homeLost: true, held: (2, 5))]);

        KnockoutDecision knockout = Assert.Single(outcome.Knockouts);
        Assert.Equal([new SeatId(4), new SeatId(2)], [knockout.Seat, knockout.By]);
        Assert.Equal([SeatOutReason.HomeControl], knockout.Reasons);
        Assert.Equal(4, knockout.Place);
        Assert.Null(outcome.Result);
    }

    /// <summary>A seat with no city hex and a destroyed home records both reasons in order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: NoCityHexes, then HomeCitiesDestroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoCityHexAndADestroyedHomeRecordBothReasons() =>
        Assert.Equal([SeatOutReason.NoCityHexes, SeatOutReason.HomeCitiesDestroyed], Decide([Seat(1), Seat(2, cities: 0, intact: 0)]).Knockouts[0].Reasons);

    /// <summary>Two of four seats knocked out on one turn share the next place.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both in place 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoOfFourShareTheNextPlace()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1), Seat(2, cities: 0, intact: 0), Seat(3, cities: 0, intact: 0), Seat(4)]);

        Assert.Equal([3, 3], outcome.Knockouts.Select(knockout => knockout.Place));
        Assert.Null(outcome.Result);
    }

    /// <summary>A mutual wipe before the turn limit ends the match without knockouts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Mutual elimination, with seat 1 winning on city hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMutualWipeBeforeTheLimitEndsTheMatch()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1, homeLost: true, cities: 3), Seat(2, homeLost: true, cities: 1)], turn: 10);

        Assert.Empty(outcome.Knockouts);
        Assert.Equal(new MatchResult(GameEndReason.MutualElimination, new SeatId(1)), outcome.Result);
        Assert.Equal([1, 2], [PlaceOf(outcome, 1), PlaceOf(outcome, 2)]);
    }

    /// <summary>A mutual wipe on the turn limit keeps the turn limit reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: TurnLimit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMutualWipeOnTheLimitKeepsTheLimitReason()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1, homeLost: true), Seat(2, homeLost: true)], turn: 30);

        Assert.Equal(GameEndReason.TurnLimit, outcome.Result?.Reason);
        Assert.Empty(outcome.Knockouts);
    }

    /// <summary>A regional mutual wipe ends the match.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Mutual elimination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADeathmatchMutualWipeEndsTheMatch() =>
        Assert.Equal(GameEndReason.MutualElimination, Decide([Seat(1, homeLost: true), Seat(2, homeLost: true)], victory: Deathmatch).Result?.Reason);

    /// <summary>Three seats wiped with the same city count share first and nobody wins.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No winner, places 1, 1, 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThreeWipedSeatsWithTheSameCountShareFirst()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1, cities: 4, intact: 0), Seat(2, cities: 4, intact: 0), Seat(3, cities: 4, intact: 0)]);

        Assert.NotNull(outcome.Result);
        Assert.Null(outcome.Result.Winner);
        Assert.Equal([1, 1, 1], outcome.FinalPlaces.Select(place => place.Place));
    }

    /// <summary>A seat that is already out stays out of a later ranking.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eighth case, where only active seats are listed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Places 1, 1, 3 for the three listed seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatAlreadyOutStaysOutOfTheRanking()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1, cities: 5, intact: 0), Seat(2, cities: 5, intact: 0), Seat(3, cities: 1, intact: 0)]);

        Assert.Equal([1, 1, 3], outcome.FinalPlaces.Select(place => place.Place));
        Assert.Null(PlaceOf(outcome, 4));
        Assert.NotNull(outcome.Result);
        Assert.Null(outcome.Result.Winner);
    }

    /// <summary>The last side standing wins when one other seat loses its home.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ninth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 1 wins by last side standing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastSideStandingWins()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1), Seat(2, homeLost: true)]);

        Assert.Equal(new MatchResult(GameEndReason.LastSideStanding, new SeatId(1)), outcome.Result);
        Assert.Equal([SeatOutReason.HomeControl], outcome.Knockouts[0].Reasons);
    }

    /// <summary>A seat with no city hex is out even while its home has urban cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: NoCityHexes only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithNoCityHexIsOutEvenWithAHome()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1), Seat(2, cities: 0, intact: 5)]);

        Assert.Equal([SeatOutReason.NoCityHexes], outcome.Knockouts[0].Reasons);
        Assert.Equal(new SeatId(1), outcome.Result?.Winner);
    }

    /// <summary>The credited seat is the one holding the most home cells, or nobody.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eleventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 2, then null, then seat 2 again with home control first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCreditGoesToTheSeatHoldingTheMost()
    {
        SeatFacts One() => Seat(1);
        SeatFacts Two() => Seat(2);

        Assert.Equal(new SeatId(2), Decide([One(), Two(), Seat(3, cities: 0, intact: 5, held: [(1, 2), (2, 5)])]).Knockouts[0].By);
        Assert.Null(Decide([One(), Two(), Seat(3, cities: 0, intact: 5)]).Knockouts[0].By);
        KnockoutDecision byHomeLoss = Decide([One(), Two(), Seat(3, homeLost: true, cities: 0, held: [(2, 5)])]).Knockouts[0];
        Assert.Equal(new SeatId(2), byHomeLoss.By);
        Assert.Equal(SeatOutReason.HomeControl, byHomeLoss.Reasons[0]);
    }

    /// <summary>The turn limit ranks the remaining seats and a tie leaves no winner.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twelfth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Places 1, 1, 3 at turn 30, and no result at turn 29.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTurnLimitRanksTheRemainingSeats()
    {
        SeatFacts[] Listed() => [Seat(1, cities: 9), Seat(2, cities: 9), Seat(3, cities: 4)];

        EndOfTurnOutcome atLimit = Decide(Listed(), turn: 30);
        EndOfTurnOutcome before = Decide(Listed(), turn: 29);

        Assert.Equal(new MatchResult(GameEndReason.TurnLimit, null), atLimit.Result);
        Assert.Equal([1, 1, 3], atLimit.FinalPlaces.Select(place => place.Place));
        Assert.Null(before.Result);
        Assert.Empty(before.FinalPlaces);
    }

    /// <summary>A seat already out is not knocked out again.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the thirteenth case, where only active seats are listed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No knockouts and the match goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatAlreadyOutIsNotKnockedOutAgain()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1), Seat(2)]);

        Assert.Empty(outcome.Knockouts);
        Assert.Null(outcome.Result);
    }

    /// <summary>A lost home credits the seat that holds the most of it, not the first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 2 with 6 cells over seat 1 with 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostHomeCreditsTheLargestHolder() =>
        Assert.Equal(new SeatId(2), Decide([Seat(1), Seat(2), Seat(3, homeLost: true, held: [(1, 4), (2, 6)])]).Knockouts[0].By);

    /// <summary>Equal home city cells credit the seat with the lower seat number.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EqualCellsCreditTheLowerSeat() =>
        Assert.Equal(new SeatId(1), Decide([Seat(1), Seat(2), Seat(3, homeLost: true, held: [(1, 5), (2, 5)])]).Knockouts[0].By);

    /// <summary>A home held entirely by Neutral is lost with no seat credited.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: HomeControl and no credit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANeutralHomeCreditsNobody()
    {
        KnockoutDecision knockout = Decide([Seat(1), Seat(2, homeLost: true)]).Knockouts[0];

        Assert.Equal([SeatOutReason.HomeControl], knockout.Reasons);
        Assert.Null(knockout.By);
    }

    /// <summary>Two of six seats knocked out on one turn share fifth place.</summary>
    /// <remarks>
    /// <para>Purpose: Covers six seats.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both in place 5, and a seat knocked out on the same turn can be credited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoOfSixShareFifthPlace()
    {
        EndOfTurnOutcome outcome = Decide([Seat(1), Seat(2), Seat(3), Seat(4), Seat(5, homeLost: true, held: [(6, 3), (1, 1)]), Seat(6, homeLost: true, held: [(5, 2)])]);

        Assert.Equal([5, 5], outcome.Knockouts.Select(knockout => knockout.Place));
        Assert.Equal([new SeatId(6), new SeatId(5)], outcome.Knockouts.Select(knockout => knockout.By));
        Assert.Null(outcome.Result);
    }
}
