using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>The dashed ring of what the selected units can reach while aiming.</summary>
/// <remarks>
/// <para>Purpose: Shows where a shot, a strike or a drop may go, as the world map's range ring does.</para>
/// <para>When to use: While an aim is on and units are selected.</para>
/// <para>Expected outcome: Loops around the union of the units' reach, clipped to the footprint. A strike or a drop reaches the whole footprint.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleReach
{
    /// <summary>Gives the cells the selected units can reach.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="units">The selected sub-units.</param>
    /// <param name="mode">The aim.</param>
    public static ImmutableSortedSet<HexCell> Cells(BattlePlanning planning, IEnumerable<SubUnit> units, AimMode mode)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(units);
        SubUnit[] chosen = [.. units];
        if (chosen.Length == 0 || mode is AimMode.None or AimMode.Launch)
        {
            return [];
        }

        if (mode != AimMode.Ranged)
        {
            return [.. planning.Context.Cells];
        }

        HashSet<HexCell> reach = [];
        foreach (SubUnit unit in chosen)
        {
            HexCell anchor = MarchBudgets.Anchor(unit, planning.Battle.SubUnits);
            int range = FireTerrain.MaxRange(planning.Context.Terrain, unit.Type, anchor);
            reach.UnionWith(planning.Context.Cells.Where(cell => range >= 1 && HexRange.IsWithin(anchor, cell, range)));
        }

        return [.. reach];
    }

    /// <summary>Gives the loops of the ring.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="units">The selected sub-units.</param>
    /// <param name="mode">The aim.</param>
    public static ImmutableArray<ImmutableArray<LatLng>> Perimeter(BattlePlanning planning, IEnumerable<SubUnit> units, AimMode mode) =>
        RangePerimeter.Loops(Cells(planning, units, mode));
}
