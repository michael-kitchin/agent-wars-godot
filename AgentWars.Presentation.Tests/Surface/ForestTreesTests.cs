using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Board;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests which forests draw deciduous trees.</summary>
/// <remarks>
/// <para>Purpose: The tropics must split the forests in both hemispheres, and a hex that straddles one is deciduous throughout.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
[Collection(LoadedMapsGroup.Name)]
public sealed class ForestTreesTests(MapFixture maps)
{
    /// <summary>The resolution of the hexes that these tests make.</summary>
    private const int Strategic = 3;

    /// <summary>The resolution of the tactical cells that these tests make.</summary>
    private const int Tactical = 5;

    /// <summary>Makes a forest tactical cell at a place.</summary>
    /// <param name="latitude">The latitude.</param>
    /// <param name="longitude">The longitude.</param>
    private static (HexCell Cell, TerrainKind Terrain) Wood(double latitude, double longitude = 10.0) => (HexGrid.CellAt(new LatLng(latitude, longitude), Tactical), TerrainKind.Forest);

    /// <summary>Gives the deciduous hexes of some forest tactical cells.</summary>
    /// <param name="cells">The cells.</param>
    private static IReadOnlySet<HexCell> Of(params (HexCell Cell, TerrainKind Terrain)[] cells) => ForestTrees.DeciduousHexes([], cells, Strategic);

    /// <summary>The tropics lie at 23.44 degrees north and south, and the line itself is tropical.</summary>
    [Theory]
    [InlineData(0.0, true)]
    [InlineData(23.44, true)]
    [InlineData(-23.44, true)]
    [InlineData(23.45, false)]
    [InlineData(-23.45, false)]
    [InlineData(60.0, false)]
    public void TheTropicsBoundTheTropicalLatitudes(double latitude, bool tropical) => Assert.Equal(tropical, ForestTrees.IsTropical(latitude));

    /// <summary>A hex is deciduous between the tropics and evergreen outside them, north and south.</summary>
    [Theory]
    [InlineData(5.0, true)]
    [InlineData(-5.0, true)]
    [InlineData(45.0, false)]
    [InlineData(-45.0, false)]
    public void AForestCellsLatitudeDecides(double latitude, bool deciduous)
    {
        var cell = Wood(latitude);
        Assert.Equal(deciduous, Of(cell).Contains(HexGrid.Parent(cell.Cell, Strategic)));
    }

    /// <summary>A hex with forest cells on both sides of a tropic draws all its trees deciduous, in either hemisphere.</summary>
    /// <param name="tropic">The tropic.</param>
    [Theory]
    [InlineData(23.44)]
    [InlineData(-23.44)]
    public void AHexThatStraddlesATropicIsDeciduous(double tropic)
    {
        HexCell hex = HexGrid.CellAt(new LatLng(tropic, 10.0), Strategic);
        HexCell[] children = [.. HexGrid.Children(hex, Tactical)];
        HexCell inside = children.First(cell => Math.Abs(HexGrid.Center(cell).Latitude) < Math.Abs(tropic));
        HexCell outside = children.First(cell => Math.Abs(HexGrid.Center(cell).Latitude) > Math.Abs(tropic));

        Assert.Contains(hex, Of((outside, TerrainKind.Forest), (inside, TerrainKind.Forest)));
        Assert.DoesNotContain(hex, Of((outside, TerrainKind.Forest), (inside, TerrainKind.Plains)));
    }

    /// <summary>A forest hex with no forest tactical cell is judged by its own center.</summary>
    [Fact]
    public void AForestHexWithoutForestCellsGoesByItsCenter()
    {
        HexCell tropical = HexGrid.CellAt(new LatLng(5.0, 10.0), Strategic);
        HexCell temperate = HexGrid.CellAt(new LatLng(50.0, 10.0), Strategic);

        IReadOnlySet<HexCell> set = ForestTrees.DeciduousHexes([(tropical, TerrainKind.Forest), (temperate, TerrainKind.Forest)], [], Strategic);

        Assert.Equal([tropical], set);
    }

    /// <summary>On the global map both trees stand, the southern tropics included, and a battle's cells follow their hex.</summary>
    [Fact]
    public void TheGlobalMapHasBothTreesAcrossTheTropics()
    {
        GameMap map = maps.Map("global");
        IReadOnlySet<HexCell> deciduous = ForestTrees.DeciduousHexes(map);
        HexCell[] forests = [.. map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Forest).Select(hex => hex.Cell)];

        Assert.All(forests.Where(cell => Math.Abs(HexGrid.Center(cell).Latitude) > 30.0), cell => Assert.DoesNotContain(cell, deciduous));
        Assert.All(forests.Where(cell => Math.Abs(HexGrid.Center(cell).Latitude) < 15.0), cell => Assert.Contains(cell, deciduous));
        Assert.Contains(forests, cell => HexGrid.Center(cell).Latitude > 30.0);
        Assert.Contains(forests, cell => HexGrid.Center(cell).Latitude < 0.0 && deciduous.Contains(cell));

        HexCell hex = forests.First(deciduous.Contains);
        HexCell[] cells = [.. HexGrid.Children(hex, map.Profile.Resolutions.Tactical)];
        Assert.Equal(cells.Length, ForestTrees.DeciduousCells(map, cells).Count);
    }
}
