using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the scenario golden files read and agree with each other.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or half-updated export before the parity tests use it.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: 24 maps, 35 starts, and every start on a known map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ScenarioGoldenFileTests
{
    /// <summary>The map IDs of the maps golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the start check look each map up.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 24 distinct IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string[] MapIds => [.. ScenarioGolden.Maps().Select(entry => entry.Args[0].GetString() ?? "")];

    /// <summary>The maps file holds the global map and 23 regions.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the export's case count and the uniqueness of the IDs.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 24 distinct IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MapsFileHoldsTwentyFourDistinctMaps()
    {
        Assert.Equal(24, MapIds.Length);
        Assert.Equal(24, MapIds.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("global", MapIds);
    }

    /// <summary>The starts file holds 35 matches on known maps.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the case count and that every start refers to a map that is in the maps file.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 35 starts, each with seats and units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StartsFileHoldsThirtyFiveMatchesOnKnownMaps()
    {
        IReadOnlyList<GoldenCase> starts = ScenarioGolden.Starts();
        Assert.Equal(35, starts.Count);
        foreach (GoldenCase start in starts)
        {
            Assert.Contains(start.Args[0].GetString(), MapIds);
            Assert.True(start.Answer.GetProperty("units").GetArrayLength() > 0);
            Assert.Equal(start.Args[1].GetArrayLength(), start.Answer.GetProperty("seats").GetArrayLength());
            Assert.Equal(JsonValueKind.Number, start.Args[3].ValueKind);
        }
    }
}
