using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Board;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the levels of a real map's terrain and cities.</summary>
/// <remarks>
/// <para>Purpose: The levels must cover what is drawn, count across strategic hexes, and be the same in a battle as on the world map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
[Collection(LoadedMapsGroup.Name)]
public sealed class TerrainLevelsTests(MapFixture maps)
{
    /// <summary>Every hinted hex and every urban cell has a level, and all three show on the map.</summary>
    [Fact]
    public void EveryHintedHexAndUrbanCellHasALevel()
    {
        GameMap map = maps.Map("western_europe");
        IReadOnlyDictionary<HexCell, HintLevel> hexes = TerrainLevels.OfHexes(map);
        IReadOnlyDictionary<HexCell, HintLevel> urban = TerrainLevels.OfUrban(map);

        Assert.Equal(map.Hexes.Values.Count(hex => !HintKinds.For(hex.Terrain).IsEmpty), hexes.Count);
        Assert.Equal(map.TacticalCells.Values.Count(cell => cell.IsUrban), urban.Count);
        Assert.Equal(Enum.GetValues<HintLevel>(), urban.Values.Distinct().Order());
        Assert.Contains(HintLevel.Low, hexes.Values);
        Assert.Contains(HintLevel.High, hexes.Values);
    }

    /// <summary>A battle's cells stand as they would if the whole map's cells were counted.</summary>
    [Fact]
    public void ABattleCountsTheWholeMapsTerrain()
    {
        GameMap map = maps.Map("western_europe");
        IReadOnlyDictionary<HexCell, HintLevel> whole = HintLevels.Of<HexCell>(
            map.TacticalCells.Where(entry => entry.Value.Terrain == AgentWars.Core.Terrain.TerrainKind.Forest).Select(entry => entry.Key).ToHashSet(),
            cell => HexGrid.Disk(cell, 1).Where(other => other != cell));
        HexCell forest = whole.Keys.Order().First();
        HexCell[] battle = [.. HexGrid.Disk(forest, 4)];
        IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfBattle(map, battle);

        Assert.All(battle.Where(whole.ContainsKey), cell => Assert.Equal(whole[cell], levels[cell]));
    }
}
