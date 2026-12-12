namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the strategic rules golden files read and have the expected sizes.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or half-updated export before the parity tests use it.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every file reads with its case count, and the matches have 14, 14 and 9 turns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrategicRulesGoldenFileTests
{
    /// <summary>Each file reads with its case count.</summary>
    /// <remarks>
    /// <para>Purpose: The reader checks the hash and the count against the manifest, and this checks the counts the tests rely on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 24, 570, 2964, 40 and 3 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryFileReadsWithItsCaseCount()
    {
        Assert.Equal(24, StrategicRulesGolden.Terrain().Count);
        Assert.Equal(570, StrategicRulesGolden.Destinations().Count);
        Assert.Equal(2964, StrategicRulesGolden.Routes().Count);
        Assert.Equal(40, StrategicRulesGolden.Passes().Count);
        Assert.Equal(3, StrategicRulesGolden.Matches().Count);
    }

    /// <summary>The three matches have 14, 14 and 9 turns.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the scripted match lengths that the whole-turn tests depend on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The turn counts in file order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMatchesHaveTheirTurns()
    {
        int[] turns = [.. StrategicRulesGolden.Matches().Select(match => match.Answer.GetProperty("turns").GetArrayLength())];
        Assert.Equal([14, 14, 9], turns);
    }
}
