using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests the terrain of a battle's cells.</summary>
/// <remarks>
/// <para>Purpose: Ports the six cases of the reference's override row test and the case of its footprint test that chooses a cell's kind, and checks the loaded packs.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TerrainOverridesTests
{
    /// <summary>Makes a classified cell.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The tactical cell.</param>
    /// <param name="parent">The strategic hex.</param>
    /// <param name="kind">The classified kind.</param>
    /// <param name="urban">Whether the cell is urban.</param>
    private static ClassifiedCell Cell(string cell, string parent, TerrainKind kind, bool urban = false) =>
        new(HexCell.Parse(cell), HexCell.Parse(parent), kind, urban);

    /// <summary>A water hex stored as coastal keeps its water children.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first override case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hex is coastal, the water child has a row, the coastal child has none and the desert child has a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWaterHexStoredAsCoastalKeepsWaterChildren()
    {
        const string parent = "8139bffffffffff";
        TerrainKind stored = GameMapLoader.StoredKind(TerrainKind.Water, new LandMass(49.5, [1], []), false);
        Assert.Equal(TerrainKind.Coastal, stored);

        ImmutableArray<TacticalOverrideRow> rows = TerrainOverrides.Build(
            [Cell("8439ac1ffffffff", parent, TerrainKind.Water), Cell("8439851ffffffff", parent, TerrainKind.Coastal), Cell("8439a01ffffffff", parent, TerrainKind.Desert)],
            new Dictionary<HexCell, TerrainKind> { [HexCell.Parse(parent)] = stored });

        Assert.Equal(TerrainKind.Water, rows.Single(row => row.Cell == HexCell.Parse("8439ac1ffffffff")).Kind);
        Assert.DoesNotContain(rows, row => row.Cell == HexCell.Parse("8439851ffffffff"));
        Assert.Equal(TerrainKind.Desert, rows.Single(row => row.Cell == HexCell.Parse("8439a01ffffffff")).Kind);
    }

    /// <summary>Open ocean leaves out its matching water children.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second override case. Only an urban cell has a row.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hex stays water and one row, for the urban cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpenOceanOmitsMatchingWaterChildren()
    {
        const string parent = "81357ffffffffff";
        TerrainKind stored = GameMapLoader.StoredKind(TerrainKind.Water, new LandMass(100, [], []), false);
        Assert.Equal(TerrainKind.Water, stored);

        ImmutableArray<TacticalOverrideRow> rows = TerrainOverrides.Build(
            [Cell("8400001ffffffff", parent, TerrainKind.Water), Cell("8400003ffffffff", parent, TerrainKind.Water, true)],
            new Dictionary<HexCell, TerrainKind> { [HexCell.Parse(parent)] = stored });

        TacticalOverrideRow row = Assert.Single(rows);
        Assert.Equal(new TacticalOverrideRow(HexCell.Parse("8400003ffffffff"), TerrainKind.Water, true), row);
    }

    /// <summary>A plains hex is unchanged.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third override case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hex stays plains and only the water child has a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlainsHexIsUnchanged()
    {
        const string parent = "812abffffffffff";
        TerrainKind stored = GameMapLoader.StoredKind(TerrainKind.Plains, new LandMass(0, [1], []), false);
        Assert.Equal(TerrainKind.Plains, stored);

        ImmutableArray<TacticalOverrideRow> rows = TerrainOverrides.Build(
            [Cell("8410001ffffffff", parent, TerrainKind.Plains), Cell("8410003ffffffff", parent, TerrainKind.Water)],
            new Dictionary<HexCell, TerrainKind> { [HexCell.Parse(parent)] = stored });

        TacticalOverrideRow row = Assert.Single(rows);
        Assert.Equal(HexCell.Parse("8410003ffffffff"), row.Cell);
        Assert.Equal(TerrainKind.Water, row.Kind);
    }

    /// <summary>A cell whose hex is missing is refused.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fourth override case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An exception that names the missing hex map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingHexThrows()
    {
        var exception = Assert.Throws<InvalidDataException>(() =>
            TerrainOverrides.Build([Cell("8400001ffffffff", "8139bffffffffff", TerrainKind.Water)], new Dictionary<HexCell, TerrainKind>()));

        Assert.Contains("missing from res1 map", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>The loaded cells resolve to their classified kind.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fifth override case, on the map the pack gives: a row, or else the hex's kind, always equals the classified kind.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every cell of the global map and of Western Europe resolves, hex 8139b is coastal and the cell 8439ac1 has an explicit water row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("global")]
    [InlineData("western_europe")]
    public void TheLoadedCellsResolveToTheirClassifiedKind(string mapId)
    {
        GameMap map = RecordedStates.MapOf(mapId);
        Dictionary<HexCell, TacticalOverrideRow> rows = TerrainOverrides.ForCells(map, map.TacticalCells.Keys).ToDictionary(row => row.Cell);

        foreach ((HexCell cell, TacticalCell found) in map.TacticalCells)
        {
            TerrainKind resolved = rows.TryGetValue(cell, out TacticalOverrideRow row) ? row.Kind : map.Hexes[map.Profile.Resolutions.StrategicParentOf(cell)].Terrain;
            Assert.Equal(found.Terrain, resolved);
        }

        Assert.NotEmpty(rows);
        if (map.Profile.IsGlobal)
        {
            Assert.Equal(TerrainKind.Coastal, map.Hexes[HexCell.Parse("8139bffffffffff")].Terrain);
            Assert.Equal(TerrainKind.Water, rows[HexCell.Parse("8439ac1ffffffff")].Kind);
        }
    }

    /// <summary>A naval passage hex is stored as coastal.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sixth override case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The passage hex is coastal, the other forest stays forest and a forest child of the passage has a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANavalPassageHexIsStoredAsCoastal()
    {
        HexCell passage = HexCell.Parse("8139bffffffffff");
        TerrainKind stored = GameMapLoader.StoredKind(TerrainKind.Forest, new LandMass(0, [], []), true);
        Assert.Equal(TerrainKind.Coastal, stored);
        Assert.Equal(TerrainKind.Forest, GameMapLoader.StoredKind(TerrainKind.Forest, new LandMass(0, [], []), false));

        ImmutableArray<TacticalOverrideRow> rows = TerrainOverrides.Build(
            [Cell("8439ac1ffffffff", "8139bffffffffff", TerrainKind.Forest)], new Dictionary<HexCell, TerrainKind> { [passage] = stored });

        Assert.Equal([TerrainKind.Forest], rows.Select(row => row.Kind));
    }

    /// <summary>A battle cell keeps its captured kind unless it has a feature override.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's footprint case about <c>battleCellTerrainKind</c>. A blank kind of the reference is a missing kind here.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The five answers of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACellKeepsItsCapturedKindUnlessItHasAFeatureOverride()
    {
        Assert.Equal(TerrainKind.Coastal, BattleTerrain.CellKind(TerrainKind.Coastal, TerrainKind.Water, false));
        Assert.Equal(TerrainKind.Water, BattleTerrain.CellKind(TerrainKind.Coastal, TerrainKind.Water, true));
        Assert.Equal(TerrainKind.Water, BattleTerrain.CellKind(null, TerrainKind.Water, false));
        Assert.Equal(TerrainKind.Coastal, BattleTerrain.CellKind(TerrainKind.Coastal, null, true));
        Assert.Null(BattleTerrain.CellKind(null, null, false));
    }

    /// <summary>A cell with no row takes the kind of its hex, then the enclosing kind.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fallback in <c>tacticalBattleTerrainKindByCell</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The row's kind for a cell with one, the hex's kind for a cell of a hex on the map and the enclosing kind for a cell of a hex that is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACellWithoutARowTakesTheKindOfItsHexThenTheEnclosingKind()
    {
        GameMap map = RecordedStates.MapOf("western_europe");
        HexCell onMap = map.Hexes.Keys.First();
        HexCell[] children = [.. map.Profile.Resolutions.TacticalChildrenOf(onMap).Take(2)];
        HexCell offMap = map.Profile.Resolutions.TacticalChildrenOf(HexGrid.Disk(onMap, 20).First(cell => !map.Hexes.ContainsKey(cell))).First();

        ImmutableSortedDictionary<HexCell, TerrainKind> kinds = BattleTerrain.KindByCell(
            map, [children[0], children[1], offMap], new Dictionary<HexCell, TerrainKind> { [children[0]] = TerrainKind.Mountain }, TerrainKind.Arctic);

        Assert.Equal(TerrainKind.Mountain, kinds[children[0]]);
        Assert.Equal(map.Hexes[onMap].Terrain, kinds[children[1]]);
        Assert.Equal(TerrainKind.Arctic, kinds[offMap]);
    }
}
