using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Movement;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Cells and contexts for the cases of ranged fire.</summary>
/// <remarks>
/// <para>Purpose: The reference's cases use bare snapshots with a footprint of chosen cells. The port's footprint comes from a real map, so these helpers pick cells of that footprint by their distance, and find the pair across a pentagon that H3 cannot measure.</para>
/// <para>When to use: By the tests of this folder.</para>
/// <para>Expected outcome: Cells inside the area of the battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FireFixtures
{
    /// <summary>A pair of cells of a pentagon hex that H3 cannot measure directly, with a battle on that hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalPentagonCrossingPair</c>.</para>
    /// <para>When to use: By the cases of line of sight and targets across an icosahedron face.</para>
    /// <para>Expected outcome: Two cells at most two steps apart, both in the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Hex">The strategic pentagon hex.</param>
    /// <param name="Area">The battle area of that hex.</param>
    /// <param name="Origin">The first cell.</param>
    /// <param name="Crossing">The second cell.</param>
    internal sealed record CrossingPair(HexCell Hex, BattleArea Area, HexCell Origin, HexCell Crossing);

    /// <summary>Lists the cells of an area at an exact distance from a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the reference's <c>gridDistance</c> searches.</para>
    /// <para>When to use: To place a unit near or far from another.</para>
    /// <para>Expected outcome: The cells in the area's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The battle world.</param>
    /// <param name="origin">The cell to measure from.</param>
    /// <param name="distance">The distance.</param>
    public static ImmutableArray<HexCell> Ring(BattleWorld world, HexCell origin, int distance) =>
        [.. world.Cells.Where(cell => HexRange.Distance(origin, cell) == distance)];

    /// <summary>Finds a pair across a pentagon with a battle area around it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that fire is not refused for a pair that H3's straight line cannot trace.</para>
    /// <para>When to use: By the cases that name the pentagon.</para>
    /// <para>Expected outcome: The first pair on the global map within two steps.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has no such pair.</para>
    /// </remarks>
    public static (GameMap Map, CrossingPair Pair) Crossing()
    {
        GameMap map = RecordedStates.MapOf("global");
        foreach (HexCell pentagon in HexGrid.Pentagons(4))
        {
            HexCell hex = HexGrid.Parent(pentagon, 1);
            if (!map.Hexes.ContainsKey(hex))
            {
                continue;
            }

            BattleArea area = BattleArea.For(map, hex);
            foreach (HexCell origin in area.Core)
            {
                foreach (HexCell crossing in area.Core.Where(cell => cell != origin && HexLines.MeasureDistance(origin, cell) is null))
                {
                    if (HexRange.Distance(origin, crossing) is <= 2)
                    {
                        return (map, new CrossingPair(hex, area, origin, crossing));
                    }
                }
            }
        }

        throw new InvalidOperationException("No pair across a pentagon within two steps.");
    }

    /// <summary>Makes terrain with one kind for every cell.</summary>
    /// <remarks>
    /// <para>Purpose: Most cases need a plain battle with a few cells changed.</para>
    /// <para>When to use: By the cases of this folder.</para>
    /// <para>Expected outcome: Terrain whose cells hold the given kinds, with the rest of the hex plains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The cells with their kinds.</param>
    /// <param name="flags">The urban, rubble and seaport cells.</param>
    public static TacticalTerrain Terrain(IEnumerable<(HexCell Cell, TerrainKind Kind)> kinds, TerrainFlags? flags = null) =>
        PlannerFixtures.Ground(TerrainKind.Plains, kinds, null, flags);

    /// <summary>Puts terrain into a context.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="BattleWorld.With"/> reads terrain from the map; the cases need their own.</para>
    /// <para>When to use: By the cases of this folder.</para>
    /// <para>Expected outcome: The same context with the given terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="terrain">The terrain.</param>
    public static BattleContext Over(BattleContext context, TacticalTerrain terrain) => context with { Terrain = terrain };

    /// <summary>Turns the step losses option on.</summary>
    public static BattleContext WithStepLosses(BattleContext context) =>
        context with { State = context.State with { Settings = context.State.Settings with { StepLosses = true } } };
}
