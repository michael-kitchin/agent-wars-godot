using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests of how a battle ends when a side has no sub-units left.</summary>
/// <remarks>
/// <para>Purpose: Ports the nine cases of the reference's <c>tacticalAnnihilation.test.ts</c>, with the human's side named and every other owner counting as the opponent.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TacticalAnnihilationTests
{
    /// <summary>The human's side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>human</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Human = Owner.Of(new SeatId(1));

    /// <summary>The opposing side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>opponent</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Opponent = Owner.Of(new SeatId(2));

    /// <summary>A third side, for the cases of two parties.</summary>
    /// <remarks>
    /// <para>Purpose: A battle of two parties can hold sub-units of an owner that is neither.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Other = Owner.Of(new SeatId(3));

    /// <summary>A battle ends for want of sub-units exactly when a side is empty.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's four <c>shouldEndTacticalBattleForAnnihilation</c> cases.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: False with both sides, true otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleEndsWhenASideIsEmpty()
    {
        Assert.False(TacticalAnnihilation.ShouldEnd([Human, Opponent], Human));
        Assert.True(TacticalAnnihilation.ShouldEnd([Opponent], Human));
        Assert.True(TacticalAnnihilation.ShouldEnd([Human], Human));
        Assert.True(TacticalAnnihilation.ShouldEnd([], Human));
    }

    /// <summary>The outcome names the winner, the loser or a mutual wipe.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's four <c>getTacticalAnnihilationOutcome</c> cases.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Ongoing, a human win, a human loss and mutual.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOutcomeNamesTheWinnerTheLoserOrAMutualWipe()
    {
        Assert.Equal(TacticalAnnihilation.HumanOutcome.Ongoing, TacticalAnnihilation.OfHumanBattle([Human, Opponent], Human));
        Assert.Equal(TacticalAnnihilation.HumanOutcome.HumanWin, TacticalAnnihilation.OfHumanBattle([Human], Human));
        Assert.Equal(TacticalAnnihilation.HumanOutcome.HumanLoss, TacticalAnnihilation.OfHumanBattle([Opponent], Human));
        Assert.Equal(TacticalAnnihilation.HumanOutcome.Mutual, TacticalAnnihilation.OfHumanBattle([], Human));
    }

    /// <summary>Two parties with sub-units are not terminal, and wiping one names the other.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's last case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No outcome with both, the survivor with one, mutual with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoPartiesWithSubUnitsAreNotTerminalAndWipingOneNamesTheOther()
    {
        Assert.Null(TacticalAnnihilation.OfTwoParties([Human, Opponent, Other], Human, Opponent));
        Assert.Equal(Human, TacticalAnnihilation.OfTwoParties([Human, Other], Human, Opponent)?.Survivor);
        Assert.True(TacticalAnnihilation.OfTwoParties([], Human, Opponent)?.IsMutual);
    }
}
