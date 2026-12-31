using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the cell looks, their encoding, the palette and the sample board.</summary>
/// <remarks>
/// <para>Purpose: Proves each cell lands in the right column, territory belongs to at most one side, the board is the same on two calls, and fog leaves the first side clear.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class CellLookTests
{
    /// <summary>The shared loader of maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loads each map once.</para>
    /// <para>When to use: By the board tests.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>Takes the shared fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Lets xunit pass the collection fixture.</para>
    /// <para>When to use: Called by xunit.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public CellLookTests(MapFixture maps) => _maps = maps;

    /// <summary>Each cell goes to its own column in both textures.</summary>
    /// <remarks>
    /// <para>Purpose: Column 0 is off the map, and column n is cell number n.</para>
    /// <para>When to use: Run after a change to the encoding.</para>
    /// <para>Expected outcome: The expected bytes in each column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EncodingPutsEachCellInItsColumn()
    {
        CellLook first = new CellLook { Ground = new RgbColor(1, 2, 3), Side = new RgbColor(4, 5, 6), HasBorder = true, Explored = true, Selected = false, Home = new RgbColor(13, 14, 15), HasHome = true, Terrain = TerrainKind.Forest };
        CellLook second = new CellLook { Ground = new RgbColor(7, 8, 9), Side = default, HasBorder = false, Explored = false, Selected = true };
        CellLook off = new CellLook { Ground = new RgbColor(10, 11, 12), Side = default, HasBorder = false, Explored = false, Selected = false };
        byte[] colors = CellLookTable.EncodeColors([first, second], off);
        Assert.Equal(36, colors.Length);
        Assert.Equal([10, 11, 12, 0, 1, 2, 3, TerrainMaterials.CodeOf(TerrainKind.Forest), 7, 8, 9, 0], colors[..12]);
        Assert.Equal([0, 0, 0, 0, 4, 5, 6, 255, 0, 0, 0, 0], colors[12..24]);
        Assert.Equal([0, 0, 0, 0, 13, 14, 15, 255, 0, 0, 0, 0], colors[24..]);
        byte[] flags = CellLookTable.EncodeFlags([first, second]);
        Assert.Equal([0, 0, 0, 0, 0, 0, 255, 0, 255, 255, 255, 0], flags);
        Assert.Equal(255, CellLookTable.EncodeFlags([first with { Dimmed = true }])[7]);
    }

    /// <summary>Every kind has a color other than the neutral off-map ground, and hex digits parse.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the palette and the color parser.</para>
    /// <para>When to use: Run after a change to the palette.</para>
    /// <para>Expected outcome: A color for each kind and a format error for a bad string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PaletteCoversEveryKind()
    {
        foreach (TerrainKind kind in Enum.GetValues<TerrainKind>())
        {
            RgbColor color = TerrainPalette.ColorOf(kind);
            Assert.NotEqual(TerrainPalette.OffMap, color);
        }

        Assert.Equal(new RgbColor(0x11, 0x5E, 0x59), RgbColor.FromHex("115E59"));
        Assert.Throws<FormatException>(() => RgbColor.FromHex("11"));
    }

    /// <summary>The board is equal on two calls, territory belongs to one side, and fog leaves the first side clear.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the rules of <see cref="SampleBoard"/> on both maps.</para>
    /// <para>When to use: Run after a change to the board.</para>
    /// <para>Expected outcome: The rules hold, and at least one hex is fogged and at least one is clear.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [InlineData("global")]
    [InlineData("western_europe")]
    public void SampleBoardFollowsItsRules(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        SampleBoard first = SampleBoard.Create(map);
        SampleBoard second = SampleBoard.Create(map);
        Assert.Equal(first.Sides.OrderBy(pair => pair.Key.ToString(), StringComparer.Ordinal), second.Sides.OrderBy(pair => pair.Key.ToString(), StringComparer.Ordinal));
        Assert.True(first.Unexplored.SetEquals(second.Unexplored));
        Assert.True(first.Sides.Count > 0);
        Assert.All(first.Sides.Values, side => Assert.InRange(side, 0, 3));
        Assert.All(map.Homes.Take(4).Select((home, index) => (home, index)), pair => Assert.All(pair.home.Hexes, cell => Assert.True(first.Sides.ContainsKey(cell))));
        Assert.All(map.Homes[0].Hexes, cell => Assert.DoesNotContain(cell, first.Unexplored));
        Assert.NotEmpty(first.Unexplored);
        Assert.True(first.Unexplored.Count < map.Hexes.Count);
        Assert.Equal(Math.Min(4, map.Homes.Length), first.SideColors.Length);
        var cells = map.Hexes.Keys.ToImmutableArray();
        HexCell chosen = cells[5];
        var looks = first.Looks(cells, chosen);
        Assert.Equal(cells.Length, looks.Length);
        Assert.Single(looks, look => look.Selected);
        Assert.True(looks[5].Selected);
    }

    /// <summary>The explored copy of a board keeps everything but the fog.</summary>
    /// <remarks>
    /// <para>Purpose: Checks <see cref="SampleBoard.Explored"/>, which the map proof uses for its weather pictures.</para>
    /// <para>When to use: Run after a change to the board.</para>
    /// <para>Expected outcome: No hex is unexplored, every look is explored, and the sides, coins and route are unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExploredBoardHasNoFog()
    {
        GameMap map = _maps.Map("western_europe");
        SampleBoard fogged = SampleBoard.Create(map);
        SampleBoard explored = fogged.Explored();
        Assert.NotEmpty(fogged.Unexplored);
        Assert.Empty(explored.Unexplored);
        Assert.Same(fogged.Sides, explored.Sides);
        Assert.Equal(fogged.Coins, explored.Coins);
        Assert.Equal(fogged.Route, explored.Route);
        var cells = map.Hexes.Keys.ToImmutableArray();
        Assert.All(explored.Looks(cells, null), look => Assert.True(look.Explored));
    }
}
