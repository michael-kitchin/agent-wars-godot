using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Tests.Diplomacy;

namespace AgentWars.Core.Tests.Outcomes;

/// <summary>Checks what a knockout does to agreements and limit notes.</summary>
/// <remarks>
/// <para>Purpose: Checks what a knockout does to agreements and limit notes.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The agreement case of <c>knockoutConsequences.test.ts</c> and two knockouts on one turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class KnockoutAgreementTests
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

    /// <summary>A knockout ends the agreements the smaller match no longer allows, and clears every limit note.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of <c>knockoutConsequences.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Exclusive allows one side while two others play and none when one is left, so the agreement ends with the game reason, and the surviving commander's note is gone.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutEndsTheAgreementsTheSmallerMatchNoLongerAllowsAndClearsEveryNote()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 1 };
        state = DiplomacyMatches.With(state, new DiplomacySettings { Agreements = AgreementOptions.Default with { NonAggression = AgreementAllowance.Exclusive } });
        (MatchDiplomacy diplomacy, SideAgreement row) = AgreementRecords.Insert(state.Diplomacy, new SideAgreement(0, new SeatId(2), new SeatId(1), AgreementKind.NonAggression, 1, 9) { Terms = "No strikes.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep, Reason = "Quiet." });
        diplomacy = AgreementLimitNotes.Write(diplomacy, new SeatId(2), new AgreementLimitNote(new SeatId(2), 1, [new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.NonAggression, new SeatId(3), 1)]));
        state = DiplomacyMatches.KnockOut(state with { Diplomacy = diplomacy }, new SeatId(3));

        MatchState after = KnockoutConsequences.Apply(state, new SeatId(3));

        SideAgreement closed = AgreementRecords.Find(after.Diplomacy, row.Id)!;
        Assert.Equal(AgreementStatus.Ended, closed.Status);
        Assert.Equal(AgreementGameClose.Reason(AgreementCloseCause.NotAllowed), closed.Reason);
        Assert.Null(AgreementLimitNotes.Of(after.Diplomacy, new SeatId(2)));
    }

    /// <summary>Two sides knocked out on one turn close what they leave on the turn that is ending.</summary>
    /// <remarks>
    /// <para>Purpose: New: the turn marks both seats before it applies the first consequence, so the first one already sees both gone.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A joint action against the second knocked-out side and the pact that exclusive no longer allows both end on turn 5, and applying the second knockout closes nothing more.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TwoSidesKnockedOutOnOneTurnCloseWhatTheyLeaveOnTheTurnThatIsEnding()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 5 };
        state = DiplomacyMatches.With(state, new DiplomacySettings { Agreements = AgreementOptions.Default with { NonAggression = AgreementAllowance.Exclusive } });
        (MatchDiplomacy diplomacy, SideAgreement pact) = AgreementRecords.Insert(state.Diplomacy, new SideAgreement(0, Own, Human, AgreementKind.NonAggression, 1, 9) { Terms = "x", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep });
        (diplomacy, SideAgreement joint) = AgreementRecords.Insert(diplomacy, new SideAgreement(0, Own, Human, AgreementKind.JointAction, 1, 9) { Terms = "y", Against = Third, Status = AgreementStatus.Active, Intent = AgreementIntent.Keep });
        state = DiplomacyMatches.KnockOut(DiplomacyMatches.KnockOut(state with { Diplomacy = diplomacy }, Second), Third);

        MatchState first = KnockoutConsequences.Apply(state, Second);
        MatchState both = KnockoutConsequences.Apply(first, Third);

        Assert.Equal([AgreementStatus.Ended, AgreementStatus.Ended], [AgreementRecords.Find(first.Diplomacy, pact.Id)!.Status, AgreementRecords.Find(first.Diplomacy, joint.Id)!.Status]);
        Assert.Equal([5, 5], [AgreementRecords.Find(both.Diplomacy, pact.Id)!.UpdatedTurn, AgreementRecords.Find(both.Diplomacy, joint.Id)!.UpdatedTurn]);
        Assert.Equal(0, AgreementEnforcement.Enforce(both, AgreementEnforcementCause.Knockout, 5).ClosedCount);
    }

}
