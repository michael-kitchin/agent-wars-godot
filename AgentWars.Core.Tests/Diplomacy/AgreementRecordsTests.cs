using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the store of recorded agreements.</summary>
/// <remarks>
/// <para>Purpose: Checks the store of recorded agreements.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementStore.test.ts</c> and the closing of an agreement by the game.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementRecordsTests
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

    /// <summary>Builds a new agreement for the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Starts from an active non-aggression agreement and lets a test change what it checks.</para>
    /// <para>When to use: In every test of this file.</para>
    /// <para>Expected outcome: An agreement that has not been recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander.</param>
    /// <param name="counterpart">The partner.</param>
    private static SideAgreement Draft(SeatId seat, SeatId counterpart) =>
        new(0, seat, counterpart, AgreementKind.NonAggression, 3, 8) { Terms = "No strikes.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep, Reason = "Quiet front." };

    /// <summary>An inserted agreement reads back with its zone and no decision.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the insert case of <c>sideAgreementStore.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The number is 1, the update turn is the start turn, the zone is kept and the decision fields are empty.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnInsertedAgreementReadsBackWithItsZoneAndNoDecision()
    {
        HexCell[] zone = [HexCell.Parse("8140fffffffffff"), HexCell.Parse("813d7ffffffffff")];
        (MatchDiplomacy d, SideAgreement row) = AgreementRecords.Insert(MatchDiplomacy.Empty, Draft(A, B) with { Kind = AgreementKind.NoEntryZone, Zone = [.. zone], UpdatedTurn = 99, Decision = AgreementDecision.Keep });

        Assert.Equal(1, row.Id);
        Assert.Equal(row.StartTurn, row.UpdatedTurn);
        Assert.Equal(zone, row.Zone);
        Assert.Equal([null, null, null], [row.Decision, row.DecisionReason, (object?)row.DecisionTurn]);
        Assert.Equal(2, AgreementRecords.Insert(d, Draft(A, C)).Agreement.Id);
    }

    /// <summary>An update writes only when a field differs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the update case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same fields change nothing, a new status moves the update turn and reports the old status, and an unknown number gives null.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnUpdateWritesOnlyWhenAFieldDiffers()
    {
        (MatchDiplomacy d, SideAgreement row) = AgreementRecords.Insert(MatchDiplomacy.Empty, Draft(A, B) with { Status = AgreementStatus.Proposed });
        var fields = new AgreementUpdate { Id = row.Id, Terms = row.Terms, Zone = row.Zone, EndTurn = row.EndTurn, Status = row.Status, Intent = row.Intent, Reason = row.Reason, TurnNumber = 5 };

        AgreementUpdateResult same = AgreementRecords.Update(d, fields)!;
        Assert.False(same.Changed);
        Assert.Same(d, same.Diplomacy);
        Assert.Equal(3, AgreementRecords.Find(d, row.Id)!.UpdatedTurn);

        AgreementUpdateResult changed = AgreementRecords.Update(d, fields with { Status = AgreementStatus.Active })!;
        Assert.True(changed.Changed);
        Assert.Equal(AgreementStatus.Proposed, changed.PreviousStatus);
        Assert.Equal(5, changed.Agreement.UpdatedTurn);
        Assert.Null(AgreementRecords.Update(d, fields with { Id = 999 }));
    }

    /// <summary>A decision is stored and replaced, and an unknown number is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the decision case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The second decision replaces the first, and an unknown number returns false.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADecisionIsStoredAndReplacedAndAnUnknownNumberIsRefused()
    {
        (MatchDiplomacy d, SideAgreement row) = AgreementRecords.Insert(MatchDiplomacy.Empty, Draft(A, B));
        (d, bool found) = AgreementRecords.SetDecision(d, row.Id, AgreementDecision.Keep, "ok", 4);
        Assert.True(found);
        (d, found) = AgreementRecords.SetDecision(d, row.Id, AgreementDecision.Break, "now", 5);
        Assert.True(found);

        SideAgreement stored = AgreementRecords.Find(d, row.Id)!;
        Assert.Equal([AgreementDecision.Break, "now", 5], [stored.Decision, stored.DecisionReason, (object?)stored.DecisionTurn]);
        Assert.False(AgreementRecords.SetDecision(d, 999, AgreementDecision.Keep, string.Empty, 4).Found);
    }

    /// <summary>A seat lists only its own agreements, in number order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the list case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The agreements of the other seat are left out.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASeatListsOnlyItsOwnAgreementsInNumberOrder()
    {
        (MatchDiplomacy d, SideAgreement first) = AgreementRecords.Insert(MatchDiplomacy.Empty, Draft(A, B));
        d = AgreementRecords.Insert(d, Draft(C, B)).Diplomacy;
        (d, SideAgreement third) = AgreementRecords.Insert(d, Draft(A, C));

        Assert.Equal([first.Id, third.Id], AgreementRecords.ForSeat(d, A).Select(row => row.Id));
    }

    /// <summary>A record refuses an agreement with oneself and an end turn before the start.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the checks case; the table's own checks stay as a second guard.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both inputs throw.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARecordRefusesASelfAgreementAndAnEndTurnBeforeTheStart()
    {
        Assert.Throws<ArgumentException>(() => AgreementRecords.Insert(MatchDiplomacy.Empty, Draft(A, A)));
        Assert.Throws<ArgumentException>(() => AgreementRecords.Insert(MatchDiplomacy.Empty, Draft(A, B) with { StartTurn = 5, EndTurn = 4 }));
    }

    /// <summary>The game ends an agreement and caps its last turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>endSideAgreementByGame</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Status ended, the reason of the cause, the earlier last turn, and a second end changes nothing.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheGameEndsAnAgreementOnItsOwnTurnWithTheFixedReason()
    {
        (MatchDiplomacy d, SideAgreement row) = AgreementRecords.Insert(MatchDiplomacy.Empty, Draft(A, B));

        (MatchDiplomacy ended, bool changed) = AgreementGameClose.End(d, row, 5, AgreementCloseCause.Replaced);

        SideAgreement stored = AgreementRecords.Find(ended, row.Id)!;
        Assert.True(changed);
        Assert.Equal([AgreementStatus.Ended, 5, 5], [stored.Status, stored.EndTurn, (object)stored.UpdatedTurn]);
        Assert.Equal(AgreementGameClose.Reason(AgreementCloseCause.Replaced), stored.Reason);
        Assert.False(AgreementGameClose.End(ended, stored, 5, AgreementCloseCause.Replaced).Changed);
    }

}
