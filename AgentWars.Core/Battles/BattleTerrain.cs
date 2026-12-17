using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles;

/// <summary>Chooses the terrain kind of each cell of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalBattleTerrainKindByCell</c> and <c>battleCellTerrainKind</c>. A battle cell keeps its own tactical kind, and a cell with no row takes the kind of its strategic hex, then the kind of the hex the battle is fought on.</para>
/// <para>When to use: When a battle starts, and when infrastructure damage refreshes the terrain.</para>
/// <para>Expected outcome: One kind for each cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleTerrain
{
    /// <summary>Chooses the kind that a battle cell keeps.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>battleCellTerrainKind</c>. The kind captured when the battle started stays in force, so a row loaded later cannot turn the cell into water under a unit standing there. A feature override is a change made in this match, so that cell follows the live kind. A missing kind stands for the reference's blank text.</para>
    /// <para>When to use: When a battle's terrain is painted, shown in a tooltip or refreshed after infrastructure damage.</para>
    /// <para>Expected outcome: The live kind when the cell has a feature override and a live kind. Otherwise the captured kind. Otherwise the live kind. Null when both are missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frozenKind">The kind captured when the battle started.</param>
    /// <param name="liveKind">The kind the map holds now.</param>
    /// <param name="cellHasFeatureOverride">Whether the cell has a feature override.</param>
    public static TerrainKind? CellKind(TerrainKind? frozenKind, TerrainKind? liveKind, bool cellHasFeatureOverride)
    {
        if (cellHasFeatureOverride && liveKind is not null)
        {
            return liveKind;
        }

        return frozenKind ?? liveKind;
    }

    /// <summary>Gives the terrain kind of each cell of a list.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalBattleTerrainKindByCell</c>.</para>
    /// <para>When to use: With the kinds that are already loaded.</para>
    /// <para>Expected outcome: One kind for each cell. A cell with a tactical kind keeps it. Another takes the kind of its hex when the hex is on the map, and the enclosing kind otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="cells">The cells, in the order of the area.</param>
    /// <param name="tacticalKinds">The kind of each cell that has a row.</param>
    /// <param name="enclosingKind">The kind of the hex the battle is fought on.</param>
    public static ImmutableSortedDictionary<HexCell, TerrainKind> KindByCell(
        GameMap map, IEnumerable<HexCell> cells, IReadOnlyDictionary<HexCell, TerrainKind> tacticalKinds, TerrainKind enclosingKind)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(tacticalKinds);
        GameLog.Trace("Choosing the terrain of a battle's cells on {0}", map.Profile.Id);
        ImmutableSortedDictionary<HexCell, TerrainKind>.Builder kinds = ImmutableSortedDictionary.CreateBuilder<HexCell, TerrainKind>();
        foreach (HexCell cell in cells)
        {
            if (tacticalKinds.TryGetValue(cell, out TerrainKind own))
            {
                kinds[cell] = own;
                continue;
            }

            kinds[cell] = map.Hexes.TryGetValue(map.Profile.Resolutions.StrategicParentCell(cell), out StrategicHex? parent) ? parent.Terrain : enclosingKind;
        }

        return kinds.ToImmutable();
    }

    /// <summary>Gives the terrain kind of each cell of a battle's area on a loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the override rows and the hex kinds from the map, as the reference does from its database when a battle starts.</para>
    /// <para>When to use: When a battle's snapshot is built.</para>
    /// <para>Expected outcome: One kind for each cell of the area.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the battle's hex is not on the map.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="area">The battle's area.</param>
    public static ImmutableSortedDictionary<HexCell, TerrainKind> ForArea(GameMap map, BattleArea area)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(area);
        GameLog.Debug("Reading the terrain of the battle area of {0}", area.Hex);
        if (!map.Hexes.TryGetValue(area.Hex, out StrategicHex? enclosing))
        {
            throw new InvalidOperationException($"The battle's hex {area.Hex} is not on the map.");
        }

        Dictionary<HexCell, TerrainKind> own = TerrainOverrides.ForCells(map, area.Cells).ToDictionary(row => row.Cell, row => row.Kind);
        return KindByCell(map, area.Cells, own, enclosing.Terrain);
    }
}
