using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Units;
using System.Globalization;

namespace AgentWars.Presentation.Orders;

/// <summary>Works out the hexes that selected units can reach and the outline around them.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>rangePerimeterModel</c> and <c>rangePerimeterGeometry</c>. While the player aims, a crimson outline shows where an order can go.</para>
/// <para>When to use: When an aim turns on, and when the selection changes during an aim.</para>
/// <para>Expected outcome: The union of the reach of every selected unit that has the aimed weapon, and the closed loops that bound it. Ranges come from the core.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RangePerimeter
{
    /// <summary>Gives the hexes that selected units can hit with a ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: Units with a ranged weapon (armor and fleets) reach their weapon range.</para>
    /// <para>When to use: When the ranged aim is on.</para>
    /// <para>Expected outcome: Every hex on the map within the weapon range of some unit. Infantry, missiles and air units add nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="units">The selected units and their hexes.</param>
    public static ImmutableSortedSet<HexCell> RangedReach(GameMap map, IEnumerable<(UnitType Type, HexCell Cell)> units) =>
        Union(map, units.Where(unit => unit.Type != UnitType.Air).Select(unit => (unit.Cell, CombatValues.WeaponRange(unit.Type))));

    /// <summary>Gives the hexes that selected air units can strike.</summary>
    /// <remarks>
    /// <para>Purpose: Every air unit reaches the strike range.</para>
    /// <para>When to use: When the strike or drop aim is on.</para>
    /// <para>Expected outcome: Every hex on the map within the strike range of some air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="units">The selected units and their hexes.</param>
    public static ImmutableSortedSet<HexCell> StrikeReach(GameMap map, IEnumerable<(UnitType Type, HexCell Cell)> units) =>
        Union(map, units.Where(unit => unit.Type == UnitType.Air).Select(unit => (unit.Cell, CombatValues.AirStrikeRange)));

    /// <summary>Gives the hexes that selected missiles can hit.</summary>
    /// <remarks>
    /// <para>Purpose: A missile reaches the map's missile range.</para>
    /// <para>When to use: When the launch aim is on.</para>
    /// <para>Expected outcome: Every hex on the map within the missile range of some missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="units">The selected units and their hexes.</param>
    public static ImmutableSortedSet<HexCell> LaunchReach(GameMap map, IEnumerable<(UnitType Type, HexCell Cell)> units) =>
        Union(map, units.Where(unit => unit.Type == UnitType.Missile).Select(unit => (unit.Cell, map.Profile.Rules.MissileRangeHexes)));

    /// <summary>Chains the outer edges of a set of hexes into closed loops.</summary>
    /// <remarks>
    /// <para>Purpose: The outline is drawn as one line for each loop, around the set and around any hole in it.</para>
    /// <para>When to use: After one of the reach methods.</para>
    /// <para>Expected outcome: Loops of at least three points, each a ring of latitudes and longitudes. An empty set gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes.</param>
    public static ImmutableArray<ImmutableArray<LatLng>> Loops(IReadOnlySet<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        if (cells.Count == 0)
        {
            return [];
        }

        List<(LatLng A, LatLng B)> segments = [];
        foreach (HexCell cell in cells.Order())
        {
            foreach (HexEdge edge in HexGrid.EdgesFrom(cell))
            {
                if (cells.Contains(HexGrid.EdgeCells(edge).Destination))
                {
                    continue;
                }

                ImmutableArray<LatLng> boundary = HexGrid.EdgeBoundary(edge);
                if (boundary.Length >= 2)
                {
                    segments.Add((boundary[0], boundary[^1]));
                }
            }
        }

        return ChainIntoLoops(segments);
    }

    /// <summary>Unites the disks of units.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the three reach methods.</para>
    /// <para>When to use: By the reach methods.</para>
    /// <para>Expected outcome: The map's hexes within the range of any unit, skipping units whose range is below 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="reaches">Each unit's hex and range.</param>
    private static ImmutableSortedSet<HexCell> Union(GameMap map, IEnumerable<(HexCell Cell, int Range)> reaches)
    {
        SortedSet<HexCell> reach = [];
        foreach ((HexCell cell, int range) in reaches.Where(item => item.Range >= 1))
        {
            reach.UnionWith(HexGrid.Disk(cell, range).Where(map.Hexes.ContainsKey));
        }

        return [.. reach];
    }

    /// <summary>Makes a text key for a point, to match the ends of segments.</summary>
    /// <remarks>
    /// <para>Purpose: Two hexes share a corner that each computes on its own, so ends are matched at seven decimals as the reference does.</para>
    /// <para>When to use: By <see cref="ChainIntoLoops"/>.</para>
    /// <para>Expected outcome: Text such as "50.1234567,8.7654321".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    private static string KeyOf(LatLng point) => string.Create(CultureInfo.InvariantCulture, $"{point.Latitude:F7},{point.Longitude:F7}");

    /// <summary>Joins segments end to end.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chainSegmentsIntoLoops</c>.</para>
    /// <para>When to use: By <see cref="Loops"/>.</para>
    /// <para>Expected outcome: Each loop starts with the first unused segment and follows matching ends until it closes or runs out. Loops of fewer than three points are dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="segments">The outer edge segments.</param>
    private static ImmutableArray<ImmutableArray<LatLng>> ChainIntoLoops(List<(LatLng A, LatLng B)> segments)
    {
        Dictionary<string, List<int>> byEnd = [];
        for (int index = 0; index < segments.Count; index++)
        {
            foreach (LatLng end in new[] { segments[index].A, segments[index].B })
            {
                string key = KeyOf(end);
                if (!byEnd.TryGetValue(key, out List<int>? list))
                {
                    list = [];
                    byEnd[key] = list;
                }

                list.Add(index);
            }
        }

        bool[] used = new bool[segments.Count];
        ImmutableArray<ImmutableArray<LatLng>>.Builder loops = ImmutableArray.CreateBuilder<ImmutableArray<LatLng>>();
        for (int start = 0; start < segments.Count; start++)
        {
            if (used[start])
            {
                continue;
            }

            used[start] = true;
            List<LatLng> loop = [segments[start].A, segments[start].B];
            string current = KeyOf(segments[start].B);
            while (true)
            {
                int next = byEnd.GetValueOrDefault(current)?.FirstOrDefault(index => !used[index], -1) ?? -1;
                if (next < 0)
                {
                    break;
                }

                used[next] = true;
                (LatLng a, LatLng b) = segments[next];
                LatLng far = string.Equals(KeyOf(a), current, StringComparison.Ordinal) ? b : a;
                loop.Add(far);
                current = KeyOf(far);
                if (string.Equals(current, KeyOf(loop[0]), StringComparison.Ordinal))
                {
                    break;
                }
            }

            if (loop.Count >= 3)
            {
                loops.Add([.. loop]);
            }
        }

        return loops.ToImmutable();
    }
}
