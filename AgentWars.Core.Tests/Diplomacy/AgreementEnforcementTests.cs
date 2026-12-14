using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks that agreements the match no longer allows are closed.</summary>
/// <remarks>
/// <para>Purpose: Checks that agreements the match no longer allows are closed.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementLimitEnforcement.test.ts</c> that a state without a database can run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementEnforcementTests
{
    /// <summary>The human seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Human = new(1);

    /// <summary>The commander seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Own = new(2);

    /// <summary>The second partner seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Second = new(3);

    /// <summary>The third partner seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Third = new(4);

    /// <summary>Builds a four-seat match on turn 5.</summary>
    /// <remarks>
    /// <para>Purpose: The cases need agreements that began on earlier turns.</para>
    /// <para>When to use: In every test of this file.</para>
    /// <para>Expected outcome: A match with one human and three AI seats, default options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState FourOnTurnFive() =>
        DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 5 };

    /// <summary>Stores one open agreement of the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Each case sets only the fields it is about.</para>
    /// <para>When to use: When a case builds its state.</para>
    /// <para>Expected outcome: An active non-aggression agreement with the second partner from turn 1 to turn 9, unless changed, and the number it was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="with">Changes the agreement before it is stored.</param>
    private static (MatchState State, int Id) Store(MatchState state, Func<SideAgreement, SideAgreement>? with = null)
    {
        var row = new SideAgreement(0, Own, Second, AgreementKind.NonAggression, 1, 9) { Terms = "No strikes.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep, Reason = "Quiet." };
        (MatchDiplomacy diplomacy, SideAgreement stored) = AgreementRecords.Insert(state.Diplomacy, with is null ? row : with(row));
        return (state with { Diplomacy = diplomacy }, stored.Id);
    }

    /// <summary>Stores choices that differ from Unlimited for some kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Each case names only the kinds it restricts.</para>
    /// <para>When to use: Before the limits are enforced.</para>
    /// <para>Expected outcome: The state with the choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="options">The choices.</param>
    private static MatchState Choose(MatchState state, AgreementOptions options) => DiplomacyMatches.With(state, new DiplomacySettings { Agreements = options });

    /// <summary>Says how one agreement stands in the stored state.</summary>
    /// <remarks>
    /// <para>Purpose: Most cases check which row was closed.</para>
    /// <para>When to use: After the limits are enforced.</para>
    /// <para>Expected outcome: The stored status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="id">The number.</param>
    private static AgreementStatus StatusOf(MatchState state, int id) => AgreementRecords.Find(state.Diplomacy, id)!.Status;

    /// <summary>Enforces the limits after an options change.</summary>
    /// <remarks>
    /// <para>Purpose: Every case but the knockout ones uses this cause.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static AgreementEnforcementResult Enforce(MatchState state) => AgreementEnforcement.Enforce(state, AgreementEnforcementCause.OptionsChanged, state.TurnNumber);

    /// <summary>Default choices close nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementLimitEnforcement.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No agreement is closed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void DefaultChoicesCloseNothing()
    {
        (MatchState state, _) = Store(FourOnTurnFive());
        (state, _) = Store(state, row => row with { Counterpart = Third, StartTurn = 3 });

        Assert.Equal(0, Enforce(state).ClosedCount);
    }

    /// <summary>Exclusive keeps the newest partner and ends the older with the game reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One closed, with the status ended, the fixed reason and the end turn cut to turn 5.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ExclusiveKeepsTheNewestPartnerAndEndsTheOlderWithTheGameReason()
    {
        (MatchState state, int older) = Store(FourOnTurnFive());
        (state, int newer) = Store(state, row => row with { Counterpart = Third, StartTurn = 3 });
        state = Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive });

        AgreementEnforcementResult result = Enforce(state);

        SideAgreement closed = AgreementRecords.Find(result.State.Diplomacy, older)!;
        Assert.Equal(1, result.ClosedCount);
        Assert.Equal([AgreementStatus.Ended, AgreementGameClose.Reason(AgreementCloseCause.NotAllowed), 5], [closed.Status, closed.Reason, (object)closed.EndTurn]);
        Assert.Equal(AgreementStatus.Active, StatusOf(result.State, newer));
    }

    /// <summary>Off closes every agreement of that kind and no other.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The pact is ended and the information sharing stays active.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OffClosesEveryAgreementOfThatKindAndNoOther()
    {
        (MatchState state, int pact) = Store(FourOnTurnFive());
        (state, int sharing) = Store(state, row => row with { Kind = AgreementKind.InformationSharing, Counterpart = Third });
        state = Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Off });

        MatchState after = Enforce(state).State;

        Assert.Equal([AgreementStatus.Ended, AgreementStatus.Active], [StatusOf(after, pact), StatusOf(after, sharing)]);
    }

    /// <summary>A proposed agreement counts like an active one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The proposed older one is ended, the newer active one stays.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AProposedAgreementCountsLikeAnActiveOne()
    {
        (MatchState state, int proposed) = Store(FourOnTurnFive(), row => row with { Status = AgreementStatus.Proposed });
        (state, int active) = Store(state, row => row with { Counterpart = Third, StartTurn = 2 });
        state = Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive });

        MatchState after = Enforce(state).State;

        Assert.Equal([AgreementStatus.Ended, AgreementStatus.Active], [StatusOf(after, proposed), StatusOf(after, active)]);
    }

    /// <summary>The human counts as a side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The newer agreement with the human stays, and the older one with an AI seat ends.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheHumanCountsAsASide()
    {
        (MatchState state, int withHuman) = Store(FourOnTurnFive(), row => row with { Counterpart = Human, StartTurn = 2 });
        (state, int withAi) = Store(state);
        state = Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive });

        MatchState after = Enforce(state).State;

        Assert.Equal([AgreementStatus.Active, AgreementStatus.Ended], [StatusOf(after, withHuman), StatusOf(after, withAi)]);
    }

    /// <summary>A closed agreement is reported as a change.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case, which read the written event, through the change that the result carries for the match recording.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One change, for the agreement, with the status ended and the status before.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AClosedAgreementIsReportedAsAChangeWithItsPreviousStatus()
    {
        (MatchState state, int pact) = Store(FourOnTurnFive());
        state = Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Off });

        AgreementRecorded change = Assert.Single(Enforce(state).Closed);

        Assert.Equal([pact, AgreementStatus.Ended, AgreementStatus.Active], [change.Agreement.Id, change.Agreement.Status, (object?)change.PreviousStatus]);
    }

    /// <summary>A second call closes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One closed, then none.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASecondCallClosesNothing()
    {
        (MatchState state, _) = Store(FourOnTurnFive());
        state = Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Off });

        AgreementEnforcementResult first = Enforce(state);

        Assert.Equal(1, first.ClosedCount);
        Assert.Equal(0, Enforce(first.State).ClosedCount);
    }

    /// <summary>Exclusive keeps only the newest agreement with one side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eighth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Under unlimited both stay. Under exclusive the older ends with the replaced reason.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ExclusiveKeepsOnlyTheNewestAgreementWithOneSide()
    {
        (MatchState state, int older) = Store(FourOnTurnFive(), row => row with { Terms = "No strikes." });
        (state, int newer) = Store(state, row => row with { Terms = "No strikes on cities.", StartTurn = 3 });

        Assert.Equal(0, Enforce(Choose(state, AgreementOptionsText.UnlimitedOptions)).ClosedCount);

        MatchState after = Enforce(Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive })).State;
        Assert.Equal([AgreementStatus.Ended, AgreementStatus.Active], [StatusOf(after, older), StatusOf(after, newer)]);
        Assert.Equal(AgreementGameClose.Reason(AgreementCloseCause.Replaced), AgreementRecords.Find(after.Diplomacy, older)!.Reason);
    }

    /// <summary>A knocked-out partner lowers the count by itself and its agreement is not rewritten.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twelfth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Nothing is closed, and both agreements keep the stored status active.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutPartnerLowersTheCountByItselfAndItsAgreementIsNotRewritten()
    {
        (MatchState state, int withOut) = Store(FourOnTurnFive());
        (state, int withIn) = Store(state, row => row with { Counterpart = Third, StartTurn = 2 });
        state = DiplomacyMatches.KnockOut(Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Limited }), Second);

        AgreementEnforcementResult result = AgreementEnforcement.Enforce(state, AgreementEnforcementCause.Knockout, 5);

        Assert.Equal(0, result.ClosedCount);
        Assert.Equal([AgreementStatus.Active, AgreementStatus.Active], [StatusOf(result.State, withOut), StatusOf(result.State, withIn)]);
    }

    /// <summary>A knockout of another side lowers the cap.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the thirteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The older agreement ends and the newer stays.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutOfAnotherSideLowersTheCap()
    {
        (MatchState state, int older) = Store(FourOnTurnFive());
        (state, int newer) = Store(state, row => row with { Counterpart = Third, StartTurn = 2 });
        state = DiplomacyMatches.KnockOut(Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Limited }), Human);

        AgreementEnforcementResult result = AgreementEnforcement.Enforce(state, AgreementEnforcementCause.Knockout, 5);

        Assert.Equal(1, result.ClosedCount);
        Assert.Equal([AgreementStatus.Ended, AgreementStatus.Active], [StatusOf(result.State, older), StatusOf(result.State, newer)]);
    }

    /// <summary>A joint action against a side that has left is closed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The joint action ends with the fixed reason.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AJointActionAgainstASideThatHasLeftIsClosed()
    {
        (MatchState state, int joint) = Store(FourOnTurnFive(), row => row with { Kind = AgreementKind.JointAction, Against = Third });
        state = DiplomacyMatches.KnockOut(state, Third);

        MatchState after = AgreementEnforcement.Enforce(state, AgreementEnforcementCause.Knockout, 5).State;

        SideAgreement closed = AgreementRecords.Find(after.Diplomacy, joint)!;
        Assert.Equal(AgreementStatus.Ended, closed.Status);
        Assert.Equal(AgreementGameClose.Reason(AgreementCloseCause.NotAllowed), closed.Reason);
    }

    /// <summary>Every active seat is checked, including a human's agreements.</summary>
    /// <remarks>
    /// <para>Purpose: New: every seat is a peer, so the enforcement does not look at AI seats alone as the reference does.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A human's agreement past the cap is closed too.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EverySeatIsCheckedIncludingAHumanThatHoldsAgreements()
    {
        (MatchState state, int mine) = Store(FourOnTurnFive(), row => row with { Seat = Human, Counterpart = Second, StartTurn = 1 });
        (state, int newer) = Store(state, row => row with { Seat = Human, Counterpart = Third, StartTurn = 3 });
        state = Choose(state, AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive });

        MatchState after = Enforce(state).State;

        Assert.Equal([AgreementStatus.Ended, AgreementStatus.Active], [StatusOf(after, mine), StatusOf(after, newer)]);
    }

}
