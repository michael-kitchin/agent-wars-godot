using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the levels of the hexes and cells of one kind.</summary>
/// <remarks>
/// <para>Purpose: Middles must rise above edges, and a rim, a line or a lone hex must stay low.</para>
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

    /// <summary>Four neighbors of the kind make a cell medium, and three do not.</summary>
    [Fact]
    public void FourNeighborsMakeACellMedium()
    {
        List<HexCell> walk = Walk(Middle);

        Assert.Equal(HintLevel.Low, Levels([Middle, walk[0], walk[2], walk[4]])[Middle]);
        IReadOnlyDictionary<HexCell, HintLevel> levels = Levels([Middle, walk[0], walk[1], walk[3], walk[4]]);
        Assert.Equal(HintLevel.Medium, levels[Middle]);
        Assert.All(walk.Where(levels.ContainsKey), cell => Assert.Equal(HintLevel.Low, levels[cell]));
    }

    /// <summary>A full ring makes the middle medium but not high, because its ring stays low.</summary>
    [Fact]
    public void AFullRingAloneStaysMedium()
    {
        IReadOnlyDictionary<HexCell, HintLevel> levels = Levels(HexGrid.Disk(Middle, 1));

        Assert.Equal(HintLevel.Medium, levels[Middle]);
        Assert.All(Ring(Middle, 1), cell => Assert.Equal(HintLevel.Low, levels[cell]));
    }

    /// <summary>A compact region is high in its middle, and its rim stays lower.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the threshold of four: the middle of a region rises above its edge.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: In a disk of radius 2 the middle and its ring are high, and the outer ring has medium cells along its sides and low cells at its corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACompactRegionRisesTowardItsMiddle()
    {
        IReadOnlyDictionary<HexCell, HintLevel> levels = Levels(HexGrid.Disk(Middle, 2));

        Assert.Equal(HintLevel.High, levels[Middle]);
        Assert.All(Ring(Middle, 1), cell => Assert.Equal(HintLevel.High, levels[cell]));
        HintLevel[] rim = [.. Ring(Middle, 2).Select(cell => levels[cell])];
        Assert.DoesNotContain(HintLevel.High, rim);
        Assert.Contains(HintLevel.Medium, rim);
        Assert.Contains(HintLevel.Low, rim);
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
        Assert.Equal(HintLevel.Medium, Levels(disk)[pentagon]);
        Assert.Equal(HintLevel.High, Levels(HexGrid.Disk(pentagon, 2))[pentagon]);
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
