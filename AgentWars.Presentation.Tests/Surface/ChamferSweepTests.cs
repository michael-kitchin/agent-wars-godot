using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the distance sweep.</summary>
/// <remarks>
/// <para>Purpose: Steps add up, diagonals are shorter than two steps and a wrapping grid crosses its seam.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChamferSweepTests
{
    /// <summary>Distances grow by the steps from a single start, over the seam only on a wrapping grid.</summary>
    /// <remarks>
    /// <para>Purpose: The transform.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The expected distances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wraps">Whether the grid wraps.</param>
    /// <param name="last">The distance of the last column from the first.</param>
    [Theory]
    [InlineData(false, 21f)]
    [InlineData(true, 3f)]
    public void DistancesSpreadFromTheStarts(bool wraps, float last)
    {
        float[] distance = [.. Enumerable.Repeat(float.MaxValue, 8 * 3)];
        distance[0] = 0f;

        InternalSweep(distance, wraps);

        Assert.Equal(3f, distance[1]);
        Assert.Equal(4f, distance[8]);
        Assert.Equal(5f, distance[9]);
        Assert.Equal(last, distance[7]);
    }

    /// <summary>A grid with no start stays at the largest value.</summary>
    /// <remarks>
    /// <para>Purpose: A map with no land, or wholly cloudy.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every texel unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGridWithNoStartStaysFar()
    {
        float[] distance = [.. Enumerable.Repeat(float.MaxValue, 8 * 3)];

        InternalSweep(distance, true);

        Assert.All(distance, value => Assert.Equal(float.MaxValue, value));
    }

    /// <summary>Sweeps a grid 8 wide and 3 high with steps of 3 across and 4 down.</summary>
    /// <param name="distance">The distances.</param>
    /// <param name="wraps">Whether the grid wraps.</param>
    private static void InternalSweep(float[] distance, bool wraps) => ChamferSweep.Run(distance, new ChamferGrid(8, 3, wraps, 3f, 4f));
}
