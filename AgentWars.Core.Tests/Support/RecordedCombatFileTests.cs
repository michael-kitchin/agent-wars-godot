using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the recorded combat extracts read and hold the totals the port's fight tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated extract before a fight test misreports.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals of the plan's table, for both matches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedCombatFileTests
{
    /// <summary>Both extracts hold the totals of the recorded fights.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts of turns, draws, orders, dice and losses.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every total equals the one that was checked when the extract was written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HoldsTheRecordedFights()
    {
        AssertTotals(RecordedCombat.FogOff(), [14, 11, 1387, 11, 873, 106, 52, 31, 12, 3, 40, 22, 14, 91, 25, 56, 60, 26, 38, 22, 35, 4, 12]);
        AssertTotals(RecordedCombat.FogOn(), [13, 10, 1388, 10, 901, 143, 64, 25, 25, 0, 49, 39, 2, 108, 35, 50, 58, 42, 55, 26, 51, 0, 0]);
    }

    /// <summary>Counts every total of one extract and compares it with the expected list.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the counting in one place for both matches.</para>
    /// <para>When to use: By <see cref="HoldsTheRecordedFights"/>.</para>
    /// <para>Expected outcome: The assertion passes when all totals match.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    /// <param name="turns">The turns of one match.</param>
    /// <param name="expected">The expected totals, in the order of the plan's table.</param>
    private static void AssertTotals(IReadOnlyList<RecordedCombatTurn> turns, int[] expected)
    {
        int Orders(string list) => turns.Sum(turn => turn.Result.GetProperty("orders").EnumerateArray()
            .Sum(side => side[1].GetProperty(list).GetArrayLength()));
        int Dice(string kind) => turns.Sum(turn => turn.Result.GetProperty("dice").EnumerateArray()
            .Sum(group => group.EnumerateArray().Count(roll => roll[0].GetString() == kind)));
        int Count(string field) => turns.Sum(turn => turn.Result.GetProperty(field).GetArrayLength());
        int[] actual =
        [
            turns.Count,
            turns.Count(turn => turn.Result.GetProperty("battleHex").ValueKind != JsonValueKind.Null),
            Count("combatDraws"),
            Count("headOnDraws"),
            Orders("moves"), Orders("ranged"), Orders("strikes"),
            Orders("ferries"), Orders("launches"), Orders("drops"),
            Dice("airStrike"), Dice("antiAir"), Dice("infrastructureCounterFire"),
            Dice("ranged"), Dice("returnFire"),
            Dice("meleeAttack"), Dice("meleeDefense"),
            Count("strikeLosses"), Count("rangedLosses"), Count("meleeLosses"),
            Count("destroyed"), Count("fortificationLosses"), Count("neutralOrders"),
        ];
        Assert.Equal(expected, actual);
    }
}
