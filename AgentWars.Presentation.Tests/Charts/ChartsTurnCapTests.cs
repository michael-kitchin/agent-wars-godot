using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the cut of a snapshot after a turn.</summary>
/// <remarks>
/// <para>Purpose: Ported case by case from the reference's chartsTurnCap.test.ts. Its last case, a snapshot with no agreement history, has no counterpart, because every agreement here carries its own lists.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChartsTurnCapTests
{
    /// <summary>Makes an active version of an agreement that ends at turn 9.</summary>
    /// <remarks>
    /// <para>Purpose: The cap cases vary only the id and turn of a version.</para>
    /// <para>When to use: Inside the agreements of <see cref="Sample"/>.</para>
    /// <para>Expected outcome: A kept version with the reason r.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The agreement id.</param>
    /// <param name="turn">The turn of the version.</param>
    private static AgreementVersion Version(int id, int turn) => new(id, turn, AgreementStatus.Active, 9, new AgreementIntention(AgreementIntent.Keep, "r"));

    /// <summary>Makes a five-turn snapshot of two AI sides with two agreements between them.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each kind of record a turn before and after the cap: seat 1 is out at turn 4, the first agreement has versions, verdicts and attacks on both sides of turn 3, and the second starts at turn 4.</para>
    /// <para>When to use: By the cap cases.</para>
    /// <para>Expected outcome: A snapshot whose last turn is 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChartsSnapshot Sample() => new(
        [new ChartSeat(new SeatId(1), true, "A", ChartsTestData.Seats("A")[0].Code, 4), new ChartSeat(new SeatId(2), true, "B", ChartsTestData.Seats("AA")[1].Code, null)],
        [.. Enumerable.Range(1, 5).Select(turn => new ChartTurn(turn, [], [], [], false, null))],
        5,
        [
            new AgreementHistoryEntry(new AgreementEntry(1, new SeatId(1), new SeatId(2), AgreementKind.NonAggression, 1), [Version(1, 1), Version(1, 4)], [new AgreementVerdict(1, 2, AgreementDecision.Keep, "a"), new AgreementVerdict(1, 4, AgreementDecision.Keep, "b")], [new AgreementAttack(1, 2, 1), new AgreementAttack(1, 5, 1)]),
            new AgreementHistoryEntry(new AgreementEntry(2, new SeatId(1), new SeatId(2), AgreementKind.NonAggression, 4), [Version(2, 4)], [], []),
        ]);

    /// <summary>Turns after the cap (reference: "turns after the cap are dropped and the cap becomes the current turn").</summary>
    /// <remarks>
    /// <para>Purpose: Cuts the turns and the current turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Turns 1 to 3 and current turn 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TurnsAfterTheCapAreDroppedAndTheCapBecomesTheCurrentTurn()
    {
        ChartsSnapshot capped = ChartsTurnCap.Cap(Sample(), 3);

        Assert.Equal([1, 2, 3], capped.Turns.Select(turn => turn.TurnNumber));
        Assert.Equal(3, capped.CurrentTurn);
    }

    /// <summary>A cap past the current turn (reference: "a cap past the current turn leaves the current turn alone").</summary>
    /// <remarks>
    /// <para>Purpose: A cap never moves the current turn forward.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The current turn stays 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACapPastTheCurrentTurnLeavesTheCurrentTurnAlone() => Assert.Equal(5, ChartsTurnCap.Cap(Sample(), 9).CurrentTurn);

    /// <summary>A seat that left later (reference: "a seat that left after the cap is still in the match").</summary>
    /// <remarks>
    /// <para>Purpose: A side that left after the cap was still playing at it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Its out turn is null at turn 3 and 4 at turn 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatLeftAfterTheCapIsStillInTheMatch()
    {
        Assert.Null(ChartsTurnCap.Cap(Sample(), 3).Seats[0].OutTurn);
        Assert.Null(ChartsTurnCap.Cap(Sample(), 3).Seats[1].OutTurn);
        Assert.Equal(4, ChartsTurnCap.Cap(Sample(), 4).Seats[0].OutTurn);
    }

    /// <summary>Agreements after the cap (reference: "agreements made, decided, or attacked after the cap are dropped").</summary>
    /// <remarks>
    /// <para>Purpose: Cuts versions, verdicts and attacks, and drops an agreement made later.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One agreement with one version, one verdict and one attack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AgreementsMadeDecidedOrAttackedAfterTheCapAreDropped()
    {
        AgreementHistoryEntry only = Assert.Single(ChartsTurnCap.Cap(Sample(), 3).Agreements);

        Assert.Equal(1, only.Entry.Id);
        Assert.Single(only.Versions);
        Assert.Single(only.Verdicts);
        Assert.Single(only.Attacks);
    }
}
