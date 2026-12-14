using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the agreement views of one commander.</summary>
/// <remarks>
/// <para>Purpose: Checks the agreement views of one commander.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementLedger.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementLedgerTests
{
    /// <summary>The first seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId A = new(1);

    /// <summary>The second seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId B = new(2);

    /// <summary>The third seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId C = new(3);

    /// <summary>The fourth seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId D = new(4);

    /// <summary>Builds a match of three seats, one of which may be out.</summary>
    /// <remarks>
    /// <para>Purpose: The ledger reads the seats, their order and whether they are active.</para>
    /// <para>When to use: In every test of this file.</para>
    /// <para>Expected outcome: A match at turn 6 with the agreements given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The agreements.</param>
    /// <param name="secondOut">Whether the second seat is knocked out.</param>
    private static MatchState Match(SideAgreement[] rows, bool secondOut = false)
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 6, Diplomacy = MatchDiplomacy.Empty with { Agreements = [.. rows] } };
        return secondOut ? DiplomacyMatches.KnockOut(state, B) : state;
    }

    /// <summary>Builds one stored agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Starts from an active non-aggression agreement of the first seat with the second.</para>
    /// <para>When to use: In every ledger test.</para>
    /// <para>Expected outcome: An agreement that each test changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SideAgreement Row(int id = 1, SeatId? counterpart = null) =>
        new(id, A, counterpart ?? B, AgreementKind.NonAggression, 3, 8) { Terms = "No strikes.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep, Reason = "Quiet.", UpdatedTurn = 3 };

    /// <summary>Builds the views of the first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Passes no turns and writes zone hexes as their own texts.</para>
    /// <para>When to use: In every ledger test.</para>
    /// <para>Expected outcome: The views.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static ImmutableArray<AgreementView> Views(MatchState state) => AgreementLedger.Build(state, A, [], zone => [.. zone.Select(cell => cell.ToString())]);

    /// <summary>An active agreement with an active side shows as active, with evidence.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementLedger.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Standing active, the no-turn evidence line and the partner's home region name.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnActiveAgreementWithAnActiveSideShowsAsActiveWithEvidence()
    {
        MatchState state = Match([Row()]);

        AgreementView view = Assert.Single(Views(state));

        Assert.Equal(AgreementStanding.Active, view.Standing);
        Assert.Equal(AgreementEvidence.NoResolvedTurn, view.Evidence);
        Assert.Equal(state.Seats[1].Home.DisplayName, view.CounterpartLabel);
        Assert.Equal(state.Seats[1].Code.ToString(), view.CounterpartCode);
    }

    /// <summary>The same agreement shows as lapsed with no evidence when the side is out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Standing lapsed and no evidence.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheSameAgreementShowsAsLapsedWithNoEvidenceWhenTheSideIsOut()
    {
        AgreementView view = Assert.Single(Views(Match([Row()], secondOut: true)));

        Assert.Equal(AgreementStanding.Lapsed, view.Standing);
        Assert.Null(view.Evidence);
    }

    /// <summary>A proposed agreement past its end turn shows as expired.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Standing expired.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AProposedAgreementPastItsEndTurnShowsAsExpired()
    {
        Assert.Equal(AgreementStanding.Expired, Assert.Single(Views(Match([Row() with { Status = AgreementStatus.Proposed, EndTurn = 5, UpdatedTurn = 5 }]))).Standing);
    }

    /// <summary>A closed agreement stays for two turns after its last change.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One last changed on turn 3 is gone at turn 6, one changed on turn 5 stays.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AClosedAgreementStaysForTwoTurnsAfterItsLastChange()
    {
        Assert.Empty(Views(Match([Row() with { Status = AgreementStatus.BrokenByMe, UpdatedTurn = 3, EndTurn = 3 }])));
        Assert.Single(Views(Match([Row() with { Status = AgreementStatus.BrokenByMe, UpdatedTurn = 5, EndTurn = 3 }])));
    }

    /// <summary>A broken agreement carries the turn it closed, and an open or expired one carries none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 5 for the broken one, null for the others.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ABrokenAgreementCarriesTheTurnItClosed()
    {
        Assert.Equal(5, Views(Match([Row() with { Status = AgreementStatus.BrokenByMe, UpdatedTurn = 5, EndTurn = 8 }]))[0].ClosedTurn);
        Assert.Null(Views(Match([Row()]))[0].ClosedTurn);
        Assert.Null(Views(Match([Row() with { Status = AgreementStatus.Proposed, EndTurn = 5, UpdatedTurn = 5 }]))[0].ClosedTurn);
    }

    /// <summary>Only an ended agreement with a game reason says why the game ended it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A game reason gives its cause on an ended agreement, and nothing else does.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OnlyAnEndedAgreementWithAGameReasonSaysWhyTheGameEndedIt()
    {
        AgreementCloseCause? Closed(string reason, AgreementStatus status = AgreementStatus.Ended) =>
            Views(Match([Row() with { Status = status, Reason = reason, UpdatedTurn = 5, EndTurn = 5 }]))[0].GameCloseCause;

        Assert.Equal(AgreementCloseCause.NotAllowed, Closed(AgreementGameClose.Reason(AgreementCloseCause.NotAllowed)));
        Assert.Equal(AgreementCloseCause.Replaced, Closed(AgreementGameClose.Reason(AgreementCloseCause.Replaced)));
        Assert.Null(Closed("We agreed to stop."));
        Assert.Null(Closed(AgreementGameClose.Reason(AgreementCloseCause.NotAllowed), AgreementStatus.BrokenByMe));
    }

    /// <summary>Views follow the other side's seat order, then the number.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case with the seat order of the match.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Agreements with the second seat come before those with the third, and equal partners go by number.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ViewsFollowTheOtherSidesSeatOrderThenTheNumber()
    {
        MatchState state = Match([Row(1, C), Row(2, B), Row(3, C), Row(4, B)]);

        Assert.Equal([2, 4, 1, 3], Views(state).Select(view => view.Id));
    }

    /// <summary>A joint action names the third side, and a decision is kept only when complete.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eighth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The third side's name, and the decision fields as stored.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AJointActionNamesTheThirdSideAndADecisionIsKeptOnlyWhenComplete()
    {
        MatchState state = Match([Row() with { Kind = AgreementKind.JointAction, Against = C, Decision = AgreementDecision.Keep, DecisionReason = "Still useful.", DecisionTurn = 5 }]);

        AgreementView view = Assert.Single(Views(state));

        Assert.Equal(state.Seats[2].Home.DisplayName, view.AgainstLabel);
        Assert.Equal([AgreementDecision.Keep, "Still useful.", 5], [view.Decision, view.DecisionReason, (object?)view.DecisionTurn]);
    }

}
