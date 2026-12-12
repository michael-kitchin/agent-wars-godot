using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Geometry;

/// <summary>Tests distance, path and range across icosahedron faces.</summary>
/// <remarks>
/// <para>Purpose: Proves that <see cref="HexRange"/> answers like the reference's fallback functions. The four expected cases come from running the reference at tag v3.10.3.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexRangeTests
{
    /// <summary>Four values from the reference match, for distance and path.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the copied pentagon bug, a pair across faces, a short pair at resolution 4 and a 24-cell path.</para>
    /// <para>When to use: Run it after a change to the search.</para>
    /// <para>Expected outcome: The reference's distances and paths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin cell.</param>
    /// <param name="destination">The destination cell.</param>
    /// <param name="straight">The H3 distance, or -1 for none.</param>
    /// <param name="distance">The distance with the search.</param>
    /// <param name="pathLength">The number of cells in the path.</param>
    /// <param name="pathStart">The first cells of the path, comma separated.</param>
    [Theory]
    [InlineData("81083ffffffffff", "81013ffffffffff", 2, 2, 2, "81083ffffffffff,81007ffffffffff")]
    [InlineData("81003ffffffffff", "8130fffffffffff", -1, 8, 9, "81003ffffffffff,8100bffffffffff,810a7ffffffffff,810afffffffffff,81153ffffffffff,8115bffffffffff,81313ffffffffff,81317ffffffffff,8130fffffffffff")]
    [InlineData("8408005ffffffff", "8408009ffffffff", -1, 2, 3, "8408005ffffffff,8408001ffffffff,8408009ffffffff")]
    [InlineData("81003ffffffffff", "81f2bffffffffff", -1, 23, 24, "81003ffffffffff")]
    public void ReferenceValuesMatch(string origin, string destination, int straight, int distance, int pathLength, string pathStart)
    {
        HexCell from = HexCell.Parse(origin);
        HexCell to = HexCell.Parse(destination);

        Assert.Equal(straight < 0 ? null : straight, HexLines.Distance(from, to));
        Assert.Equal(distance, HexRange.Distance(from, to));
        ImmutableArray<HexCell> path = Assert.NotNull(HexRange.Path(from, to));
        Assert.Equal(pathLength, path.Length);
        Assert.Equal(pathStart.Split(','), path.Take(pathStart.Split(',').Length).Select(cell => cell.ToString()));
    }

    /// <summary>The search agrees with <see cref="HexLines"/> wherever H3 can measure.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that <c>Distance</c> uses H3 first and keeps its answers.</para>
    /// <para>When to use: Run it after a change to the range functions.</para>
    /// <para>Expected outcome: Equal distances for 500 measurable pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DistanceMatchesHexLinesWhereMeasurable()
    {
        foreach (GoldenCase golden in H3GoldenFile.Read("gridDistance").Where(golden => golden.ErrorCode is null).Take(500))
        {
            HexCell from = HexCell.Parse(golden.Text(0));
            HexCell to = HexCell.Parse(golden.Text(1));
            Assert.Equal(golden.Answer.GetInt32(), HexRange.Distance(from, to));
        }
    }

    /// <summary>Asking for the nearest cell first or the farthest first gives the same answers.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that stopping at a destination and resuming later cannot change an answer.</para>
    /// <para>When to use: Run it after a change to the search.</para>
    /// <para>Expected outcome: Equal distances from two fresh searches, in two orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AskingOrderDoesNotChangeAnswers()
    {
        HexCell origin = HexCell.Parse("81eabffffffffff");
        List<HexCell> targets = [.. H3GoldenFile.Read("gridDistance")
            .Where(golden => golden.ErrorCode is not null && golden.Text(0) == origin.ToString())
            .Select(golden => HexCell.Parse(golden.Text(1))).Distinct().Take(40)];
        Assert.True(targets.Count > 5);
        var nearestFirst = new HexSearchCache(10, int.MaxValue);
        var farthestFirst = new HexSearchCache(10, int.MaxValue);
        Dictionary<HexCell, int?> reference = targets.ToDictionary(target => target, target => new HexSearchCache(10, int.MaxValue).Distance(origin, target));

        foreach (HexCell target in targets.OrderBy(target => reference[target] ?? int.MaxValue))
        {
            Assert.Equal(reference[target], nearestFirst.Distance(origin, target));
        }

        foreach (HexCell target in targets.OrderByDescending(target => reference[target] ?? int.MaxValue))
        {
            Assert.Equal(reference[target], farthestFirst.Distance(origin, target));
        }
    }

    /// <summary>The range check agrees with a fresh disk.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>IsWithin</c> against the reference's disk membership, which is the same set at any range.</para>
    /// <para>When to use: Run it after a change to the range functions.</para>
    /// <para>Expected outcome: Equal answers for ranges 3, 6 and 10 on 20 pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IsWithinAgreesWithADisk()
    {
        foreach ((HexCell origin, HexCell destination) in UnmeasurablePairs.Take(20))
        {
            foreach (int range in new[] { 3, 6, 10 })
            {
                Assert.Equal(HexGrid.Disk(origin, range).Contains(destination), HexRange.IsWithin(origin, destination, range));
            }
        }
    }

    /// <summary>A range above 64 reaches farther than a distance does, and does not change later distances.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the limit of 64 steps holds for distance and path only, as in the reference, even when a range check has already searched farther.</para>
    /// <para>When to use: Run it after a change to the search's limits.</para>
    /// <para>Expected outcome: In range at 100 steps, not at 64, and no distance or path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LongRangesReachPastTheDistanceLimit()
    {
        HexCell origin = HexGrid.CellAt(new LatLng(0, 0), 3);
        HexCell destination = HexGrid.CellAt(new LatLng(0, 75), 3);
        Assert.Null(HexLines.Distance(origin, destination));

        Assert.False(HexRange.IsWithin(origin, destination, 64));
        Assert.True(HexRange.IsWithin(origin, destination, 100));
        Assert.Null(HexRange.Distance(origin, destination));
        Assert.Null(HexRange.Path(origin, destination));
    }

    /// <summary>Every step of a path across faces is one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that fallback paths join neighbors and run from the origin to the destination.</para>
    /// <para>When to use: Run it after a change to the search.</para>
    /// <para>Expected outcome: Each cell lies in the disk of distance 1 around the one before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FallbackPathStepsAreNeighbors()
    {
        foreach ((HexCell origin, HexCell destination) in UnmeasurablePairs.Take(20))
        {
            ImmutableArray<HexCell> path = Assert.NotNull(HexRange.Path(origin, destination));

            Assert.Equal(origin, path[0]);
            Assert.Equal(destination, path[^1]);
            for (int step = 1; step < path.Length; step++)
            {
                Assert.Contains(path[step], HexGrid.Disk(path[step - 1], 1));
            }
        }
    }

    /// <summary>Cells of different resolutions have no distance, path or range.</summary>
    /// <remarks>
    /// <para>Purpose: A search could never reach a cell of another resolution, so these answer at once.</para>
    /// <para>When to use: Run it after a change to the range functions.</para>
    /// <para>Expected outcome: Null, null and false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DifferentResolutionsGiveNothing()
    {
        HexCell strategic = HexCell.Parse("81003ffffffffff");
        HexCell tactical = HexCell.Parse("8408005ffffffff");

        Assert.Null(HexRange.Distance(strategic, tactical));
        Assert.Null(HexRange.Path(strategic, tactical));
        Assert.False(HexRange.IsWithin(strategic, tactical, 100));
    }
}
