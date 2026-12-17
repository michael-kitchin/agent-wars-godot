using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Battles.Fire;

/// <summary>Tells which cells of a battle hold infrastructure that fire can destroy.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>tacticalHasStrikeableInfrastructure</c>. Only cells of the core that are not rubble count: a cell with urban, airport or seaport features, or one on a road or railway that rubble has not cut.</para>
/// <para>When to use: When ranged targets are listed, when a ranged order is checked and when a beat finds the shots that aim at infrastructure.</para>
/// <para>Expected outcome: False for every margin cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrikeableInfrastructure
{
    /// <summary>Tells whether a cell holds infrastructure that a shot can destroy now.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's order: core cell, then no rubble, then urban, then seaport, then a feature of the cell on the map, then a transport corridor.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: True when the cell can be rubbled.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="cell">The cell to test.</param>
    public static bool Holds(BattleContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Looking for strikeable infrastructure on {0}", cell);
        if (!context.Area.IsCore(cell) || context.Battle.Rubble.Contains(cell))
        {
            return false;
        }

        if (context.Battle.Urban.Contains(cell) || context.Battle.Seaports.Contains(cell))
        {
            return true;
        }

        if (!context.State.Rubble.ContainsKey(cell) && context.Map.TacticalCells.TryGetValue(cell, out TacticalCell found) && (found.IsUrban || found.IsAirport || found.IsSeaport))
        {
            return true;
        }

        return HasCorridor(context.Map, cell, context.Battle.Rubble);
    }

    /// <summary>Tells whether a cell lies on a road or railway that rubble has not cut.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCellHasActiveTransportCorridor</c> over the raw side lists of the map.</para>
    /// <para>When to use: By <see cref="Holds"/> and when rubble is placed on a cell that has no row.</para>
    /// <para>Expected outcome: False for a rubble cell.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="rubble">The rubble cells of the battle.</param>
    public static bool HasCorridor(GameMap map, HexCell cell, IReadOnlySet<HexCell> rubble)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(rubble);
        return !rubble.Contains(cell)
            && ((map.RoadSides.TryGetValue(cell, out RoadRailSides? road) && road.Flags.Contains(true)) || (map.RailSides.TryGetValue(cell, out RoadRailSides? rail) && rail.Flags.Contains(true)));
    }
}
