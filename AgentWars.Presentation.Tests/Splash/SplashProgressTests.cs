using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Splash;

namespace AgentWars.Presentation.Tests.Splash;

/// <summary>Tests the splash bar's fraction and stages.</summary>
/// <remarks>
/// <para>Purpose: Proves that the bar starts at 0, grows, stays below the next stage and ends at 1.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SplashProgressTests
{
    /// <summary>Each stage starts at the sum of the earlier weights, and the end is 1.</summary>
    /// <remarks>
    /// <para>Purpose: The bar begins empty and ends full.</para>
    /// <para>When to use: Run after a change to the weights.</para>
    /// <para>Expected outcome: The starts and the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StagesStartAtTheEarlierWeights()
    {
        Assert.Equal(0.0, SplashProgress.Fraction(SplashStage.ReadingMaps, 0), 9);
        Assert.Equal(SplashProgress.ReadingMapsWeight, SplashProgress.Fraction(SplashStage.ReadingMapData, 0), 9);
        Assert.Equal(SplashProgress.ReadingMapsWeight + SplashProgress.ReadingMapDataWeight, SplashProgress.Fraction(SplashStage.BuildingTerrain, 0), 9);
        Assert.Equal(SplashProgress.ReadingMapsWeight + SplashProgress.ReadingMapDataWeight + SplashProgress.BuildingTerrainWeight, SplashProgress.Fraction(SplashStage.DrawingTheMap, 0), 9);
        Assert.Equal(1.0, SplashProgress.ReadingMapsWeight + SplashProgress.ReadingMapDataWeight + SplashProgress.BuildingTerrainWeight + SplashProgress.DrawingTheMapWeight, 9);
        Assert.Equal(1.0, SplashProgress.Fraction(SplashStage.Done, 0), 9);
    }

    /// <summary>Within a stage the bar never falls and never reaches the next stage.</summary>
    /// <remarks>
    /// <para>Purpose: A stage that runs long holds below the next one.</para>
    /// <para>When to use: Run after a change to the fraction.</para>
    /// <para>Expected outcome: A rising run below the next start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(SplashStage.ReadingMaps, SplashStage.ReadingMapData)]
    [InlineData(SplashStage.ReadingMapData, SplashStage.BuildingTerrain)]
    [InlineData(SplashStage.BuildingTerrain, SplashStage.DrawingTheMap)]
    [InlineData(SplashStage.DrawingTheMap, SplashStage.Done)]
    public void AStageStaysBelowTheNextOne(SplashStage stage, SplashStage next)
    {
        double last = SplashProgress.Fraction(stage, -5);
        foreach (long milliseconds in new long[] { 0, 1, 500, 4000, 7000, 60_000, long.MaxValue })
        {
            double fraction = SplashProgress.Fraction(stage, milliseconds);
            Assert.True(fraction >= last, $"Fell at {milliseconds} ms");
            Assert.True(fraction < SplashProgress.Fraction(next, 0), $"Reached the next stage at {milliseconds} ms");
            last = fraction;
        }
    }

    /// <summary>A stage that runs long keeps moving.</summary>
    /// <remarks>
    /// <para>Purpose: A bar that stops looks like a hang.</para>
    /// <para>When to use: Run after a change to the curve.</para>
    /// <para>Expected outcome: The fraction rises at every later time, well past the expected time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(SplashStage.ReadingMaps, SplashProgress.ReadingMapsMilliseconds)]
    [InlineData(SplashStage.ReadingMapData, SplashProgress.ReadingMapDataMilliseconds)]
    [InlineData(SplashStage.BuildingTerrain, SplashProgress.BuildingTerrainMilliseconds)]
    [InlineData(SplashStage.DrawingTheMap, SplashProgress.DrawingTheMapMilliseconds)]
    public void AStageKeepsMovingPastItsExpectedTime(SplashStage stage, long expected)
    {
        double last = SplashProgress.Fraction(stage, 0);
        for (long milliseconds = 100; milliseconds <= expected * 4; milliseconds += 100)
        {
            double fraction = SplashProgress.Fraction(stage, milliseconds);
            Assert.True(fraction > last, $"Stood still at {milliseconds} ms");
            last = fraction;
        }
    }

    /// <summary>The stage follows the maps, the backdrop and the load's step.</summary>
    /// <remarks>
    /// <para>Purpose: Unread maps come first, a settled backdrop ends the work, and only the terrain step is the terrain stage.</para>
    /// <para>When to use: Run after a change to the rule.</para>
    /// <para>Expected outcome: The documented stage for each combination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(false, false, null, SplashStage.ReadingMaps)]
    [InlineData(false, true, LoadSteps.BuildingTerrain, SplashStage.ReadingMaps)]
    [InlineData(true, true, null, SplashStage.Done)]
    [InlineData(true, true, LoadSteps.BuildingTerrain, SplashStage.Done)]
    [InlineData(true, false, null, SplashStage.ReadingMapData)]
    [InlineData(true, false, LoadSteps.ReadingMapData, SplashStage.ReadingMapData)]
    [InlineData(true, false, LoadSteps.BuildingTerrain, SplashStage.BuildingTerrain)]
    [InlineData(true, false, LoadSteps.DrawingTheMap, SplashStage.DrawingTheMap)]
    public void TheStageFollowsTheWork(bool mapsRead, bool settled, string? step, SplashStage stage) => Assert.Equal(stage, SplashProgress.StageOf(mapsRead, settled, step));
}
