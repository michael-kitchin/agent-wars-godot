using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the exported combat files read and hold the totals the port's fight tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated export before a fight test misreports.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals of the plan's table.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedCombatFileTests
{
    /// <summary>The totals over the 60 exported turns.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts of draws, events, dice, losses, cargo and orders.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every total equals the one that was checked when the export was written.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheTurnsHoldTheirTotals()
    {
        IReadOnlyList<JsonElement> results = [.. ExportedCombat.Turns().Select(entry => entry.Answer)];
        int Count(string field) => results.Sum(result => result.GetProperty(field).GetArrayLength());
        int Dice(string kind, int? column = null, string? value = null) => results.Sum(result => result.GetProperty("dice").EnumerateArray()
            .Sum(group => group.EnumerateArray().Count(roll => roll[0].GetString() == kind && (column is null || roll[column.Value].GetString() == value))));
        int Events(string target) => results.Sum(result => result.GetProperty("destroyed").EnumerateArray().Count(row => row[1].GetString() == target));
        int Orders(bool human, string list) => results.Sum(result => result.GetProperty("orders").EnumerateArray()
            .Where(side => (side[0].GetString() == "human") == human).Sum(side => side[1].GetProperty(list).GetArrayLength()));
        int Cargo(string state) => results.Sum(result => result.GetProperty(state).GetProperty("cargo").GetArrayLength());
        string[] lists = ["moves", "ranged", "strikes", "ferries", "launches", "drops"];

        Assert.Equal(60, results.Count);
        Assert.Equal([5994, 11], [Count("combatDraws"), Count("headOnDraws")]);
        Assert.Equal([97, 189, 105], [Count("launches"), Count("destroyed"), Count("fortificationLosses")]);
        Assert.Equal([86, 52, 51], [Events("urban"), Events("airport"), Events("seaport")]);
        Assert.Equal([70, 158], [Count("ferries"), Count("drops")]);
        Assert.Equal(74, results.Sum(result => result.GetProperty("drops").EnumerateArray().Count(row => row[2].GetInt32() == 0)));
        Assert.Equal([151, 140], [Dice("airStrike"), Dice("antiAir")]);
        Assert.Equal([25, 30, 36], [Dice("infrastructureCounterFire", 2, "urban"), Dice("infrastructureCounterFire", 2, "airport"), Dice("infrastructureCounterFire", 2, "seaport")]);
        Assert.Equal([447, 475, 573, 712], [Dice("ranged"), Dice("returnFire"), Dice("meleeAttack"), Dice("meleeDefense")]);
        Assert.Equal([247, 351, 371], [Count("strikeLosses"), Count("rangedLosses"), Count("meleeLosses")]);
        Assert.Equal([750, 378], [Cargo("before"), Cargo("after")]);
        Assert.Equal([268, 187, 64, 34, 35, 68], lists.Select(list => Orders(true, list)));
        Assert.Equal([449, 309, 101, 56, 62, 112], lists.Select(list => Orders(false, list)));
    }

    /// <summary>The totals of the automatic fire and weather files.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the case counts and the sizes of the generated orders.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 15 fire cases with 253, 73, 45 and 30 rows, and 18 weather cases.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFireAndWeatherFilesHoldTheirTotals()
    {
        IReadOnlyList<GoldenCase> fire = ExportedCombat.Fire();
        int Rows(string field) => fire.Sum(entry => entry.Answer.GetProperty(field).GetArrayLength());

        Assert.Equal(15, fire.Count);
        Assert.Equal([253, 73, 45, 30], [Rows("given"), Rows("moves"), Rows("ranged"), Rows("strikes")]);
        Assert.Equal(18, ExportedCombat.Weather().Count);
    }
}
