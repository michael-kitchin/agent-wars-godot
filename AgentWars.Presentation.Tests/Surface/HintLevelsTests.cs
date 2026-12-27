using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the levels of the hexes and cells of one kind.</summary>
/// <remarks>
/// <para>Purpose: Middles must rise above edges, and a line or a lone hex must stay low.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HintLevelsTests
{
    /// <summary>A strategic hex in western Europe.</summary>
    private static readonly HexCell Middle = HexCell.Parse("831f98fffffffff");

    /// <summary>The levels of some cells of the grid.</summary>
    private static IReadOnlyDictionary<HexCell, HintLevel> Levels(IEnumerable<HexCell> cells) =>
        HintLevels.Of<HexCell>(cells.ToHashSet(), cell => HexGrid.Disk(cell, 1).Where(other => other != cell));

    /// <summary>The cells exactly a distance from the middle.</summary>
    private static HexCell[] Ring(HexCell center, int distance) => [.. HexGrid.Disk(center, distance).Except(HexGrid.Disk(center, distance - 1))];

    /// <summary>A lone hex and a line of hexes stay low.</summary>
    [Fact]
    public void ALoneHexAndALineStayLow()
    {
        Assert.Equal(HintLevel.Low, Assert.Single(Levels([Middle])).Value);

        // Two neighbors that do not touch each other make a line of three through the middle.
        HexCell[] around = Ring(Middle, 1);
        HexCell opposite = around.First(other => other != around[0] && !HexGrid.Disk(around[0], 1).Contains(other) && !HexGrid.Disk(other, 1).Intersect(around).Intersect(HexGrid.Disk(around[0], 1)).Any());
        Assert.All(Levels([around[0], Middle, opposite]).Values, level => Assert.Equal(HintLevel.Low, level));
    }

    /// <summary>The ring around a cell, in the order that walks round it.</summary>
    private static List<HexCell> Walk(HexCell center)
    {
        HexCell[] ring = Ring(center, 1);
        List<HexCell> walk = [ring[0]];
        while (walk.Count < ring.Length)
        {
            walk.Add(ring.First(cell => !walk.Contains(cell) && HexGrid.Disk(walk[^1], 1).Contains(cell)));
        }

        return walk;
    }

    /// <summary>A cell with three lone neighbors is medium, and they stay low.</summary>
    [Fact]
    public void ThreeLowNeighborsMakeACellMedium()
    {
        List<HexCell> walk = Walk(Middle);
        IReadOnlyDictionary<HexCell, HintLevel> levels = Levels([Middle, walk[0], walk[2], walk[4]]);

        Assert.Equal(HintLevel.Medium, levels[Middle]);
        Assert.All([walk[0], walk[2], walk[4]], cell => Assert.Equal(HintLevel.Low, levels[cell]));
    }

    /// <summary>A disk with one cell of its ring missing shows all three levels.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the two passes to exact answers, with a hole and with the edge of the set.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The middle and the far cell of the arc are high, its neighbors in the arc medium, and its two ends low.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADiskWithAGapShowsThreeLevels()
    {
        List<HexCell> arc = Walk(Middle)[..5];
        IReadOnlyDictionary<HexCell, HintLevel> levels = Levels([Middle, .. arc]);

        Assert.Equal(HintLevel.High, levels[Middle]);
        Assert.Equal([HintLevel.Low, HintLevel.Medium, HintLevel.High, HintLevel.Medium, HintLevel.Low], arc.Select(cell => levels[cell]));
    }

    /// <summary>A filled disk of radius 2 is high everywhere, its rim included.</summary>
    /// <remarks>
    /// <para>Purpose: Records what the owner's rule gives for a compact region: a rim cell has three or more neighbors, which are all medium.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Nineteen high cells, and a line that leaves the disk ends low.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACompactRegionIsHighToItsRim()
    {
        Assert.All(Levels(HexGrid.Disk(Middle, 2)).Values, level => Assert.Equal(HintLevel.High, level));

        HexCell tip = Ring(Middle, 3).First(cell => HexGrid.Disk(cell, 1).Intersect(HexGrid.Disk(Middle, 2)).Count() == 1);
        Assert.Equal(HintLevel.Low, Levels([.. HexGrid.Disk(Middle, 2), tip])[tip]);
    }

    /// <summary>A hole takes a neighbor from the cells around it.</summary>
    [Fact]
    public void MissingNeighborsLowerACell() =>
        Assert.All(Levels(Ring(Middle, 1)).Values, level => Assert.Equal(HintLevel.Low, level));

    /// <summary>A pentagon counts its five neighbors.</summary>
    [Fact]
    public void APentagonCountsItsFiveNeighbors()
    {
        HexCell pentagon = HexGrid.Pentagons(3)[0];
        HexCell[] disk = [.. HexGrid.Disk(pentagon, 1)];

        Assert.Equal(6, disk.Length);
        Assert.Equal(HintLevel.High, Levels(disk)[pentagon]);
    }

    /// <summary>The fine cells of a city inside and across a strategic hex count each other.</summary>
    [Fact]
    public void ACitysCellsCountAcrossStrategicHexes()
    {
        HexCell cell = HexGrid.CellAt(HexGrid.Boundary(Middle)[0], 6);
        HexCell[] city = [.. HexGrid.Disk(cell, 3)];

        Assert.True(city.Select(other => HexGrid.Parent(other, 3)).Distinct().Count() > 1);
        Assert.Equal(HintLevel.High, Levels(city)[cell]);
    }
}
