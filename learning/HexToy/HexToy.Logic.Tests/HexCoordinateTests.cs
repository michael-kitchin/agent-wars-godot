namespace HexToy.Logic.Tests;

/// <summary>Checks the distance and neighbor contract of <see cref="HexCoordinate"/>.</summary>
/// <remarks>
/// <para>Purpose: Guards the hex arithmetic that every other type relies on.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class HexCoordinateTests
{
    /// <summary>Checks distances in several directions, including negative coordinates.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the formula holds across quadrants.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Each pair has the listed distance in both directions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0, 0, 0, 0, 0)]
    [InlineData(0, 0, 1, 0, 1)]
    [InlineData(0, 0, 2, -1, 2)]
    [InlineData(-3, 2, 2, -1, 5)]
    [InlineData(-2, -2, 2, 2, 8)]
    public void DistanceCountsStepsInBothDirections(int q1, int r1, int q2, int r2, int expected)
    {
        var first = new HexCoordinate(q1, r1);
        var second = new HexCoordinate(q2, r2);

        Assert.Equal(expected, first.DistanceTo(second));
        Assert.Equal(expected, second.DistanceTo(first));
    }

    /// <summary>Checks that only the six adjacent hexes count as neighbors.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the neighbor test accepts edges and rejects the origin and farther hexes.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Six neighbors pass, and the hex itself and a hex two steps away fail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeighborsAreExactlyTheSixAdjacentHexes()
    {
        var center = new HexCoordinate(-1, 1);
        HexCoordinate[] neighbors =
        [
            new(0, 1), new(-2, 1), new(-1, 2), new(-1, 0), new(0, 0), new(-2, 2),
        ];

        Assert.All(neighbors, hex => Assert.True(center.IsNeighborOf(hex)));
        Assert.False(center.IsNeighborOf(center));
        Assert.False(center.IsNeighborOf(new HexCoordinate(1, 1)));
    }
}
