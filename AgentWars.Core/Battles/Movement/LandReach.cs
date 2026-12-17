using System.Collections.Generic;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The cells an infantry or armor unit can reach within a movement budget.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalLandReachabilityWithinBudget.ts</c>. A search by state (cell and the cell before it) finds the cheapest cost to every cell, then adds blocked goals that one step from a reached cell can still enter, and the terrain bonus stops.</para>
/// <para>When to use: When the legal destinations of a land sub-unit are listed.</para>
/// <para>Expected outcome: The cells in the reference's order: reached cells in the order they were first priced, then blocked goals in footprint order, then bonus stops.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LandReach
{
    /// <summary>Lists the cells a land unit can reach.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>collectInfantryArmorReachableWithinBudget</c>.</para>
    /// <para>When to use: By the legal move destinations of a human and the tools of a model.</para>
    /// <para>Expected outcome: Distinct cells, never the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march. Its goal is ignored and treated as none.</param>
    /// <param name="budget">The movement points of the beat.</param>
    public static List<HexCell> Within(MarchStepContext context, int budget)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Searching the land cells within {0} points", budget);
        HexCell start = context.Ends.Start;
        MarchEnds ends = new(start, null);
        UnitType type = context.MoveType;
        var distance = new Dictionary<LandState, double>();
        var heap = new NumericMinHeap<LandState>();
        var first = new LandState(start, null);
        distance[first] = 0;
        heap.Push(first, 0);
        var bestCost = new OrderedDictionary<HexCell, double> { [start] = 0 };
        var bestPrevious = new Dictionary<HexCell, HexCell?> { [start] = null };
        while (heap.Pop() is { } node)
        {
            (LandState state, double d) = node;
            if (d != distance[state] || d > budget)
            {
                continue;
            }

            foreach (HexCell near in context.NeighborsOf(state.Cell))
            {
                if (!LandMarchCosts.Relaxes(type, context.Terrain, state, near, ends))
                {
                    continue;
                }

                double step = LandMarchCosts.Cost(type, state.Cell, near, context.Terrain, context.Weather);
                if (!double.IsFinite(step) || step <= 0)
                {
                    continue;
                }

                double next = d + step;
                if (next > budget)
                {
                    continue;
                }

                var key = new LandState(near, state.Cell);
                if (distance.TryGetValue(key, out double known) && next >= known)
                {
                    continue;
                }

                distance[key] = next;
                heap.Push(key, next);
                if (!bestCost.TryGetValue(near, out double best) || next < best)
                {
                    bestCost[near] = next;
                    bestPrevious[near] = state.Cell;
                }
            }
        }

        List<HexCell> found = [.. bestCost.Where(pair => pair.Key != start && pair.Value <= budget).Select(pair => pair.Key)];
        HashSet<HexCell> foundSet = [.. found];
        AddBlockedGoals(context, budget, bestCost, bestPrevious, found, foundSet);
        if (context.TerrainBonusCategory is null)
        {
            return found;
        }

        IEnumerable<(HexCell, double, HexCell?)> reached = bestCost.Select(pair => (pair.Key, pair.Value, bestPrevious.GetValueOrDefault(pair.Key)));
        return [.. found, .. MarchStepCost.BonusStopsFromReached(context, reached, foundSet, budget)];
    }

    /// <summary>Adds the goals that blocked ground allows as the last step of a march.</summary>
    /// <remarks>
    /// <para>Purpose: The second loop of the reference's search: a goal the unit may not stand on without a line is reachable when a reached neighbor can step onto it within the budget.</para>
    /// <para>When to use: By <see cref="Within"/> only.</para>
    /// <para>Expected outcome: Appends each such goal once, in the order of the march set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="budget">The movement points of the beat.</param>
    /// <param name="bestCost">The cheapest cost to each reached cell, in the order priced.</param>
    /// <param name="bestPrevious">The cell before each reached cell on its cheapest way.</param>
    /// <param name="found">The cells found so far, which gets the new goals.</param>
    /// <param name="foundSet">The same cells for lookups.</param>
    private static void AddBlockedGoals(MarchStepContext context, int budget, OrderedDictionary<HexCell, double> bestCost, Dictionary<HexCell, HexCell?> bestPrevious, List<HexCell> found, HashSet<HexCell> foundSet)
    {
        HexCell start = context.Ends.Start;
        foreach (HexCell goal in context.Set.Cells)
        {
            if (goal == start || foundSet.Contains(goal) || !EnterCosts.BlocksWithoutTransport(context.MoveType, context.Terrain, goal))
            {
                continue;
            }

            foreach (HexCell near in context.NeighborsOf(goal))
            {
                if (!bestCost.TryGetValue(near, out double cost) || cost > budget)
                {
                    continue;
                }

                HexCell? previous = near == start ? null : bestPrevious.GetValueOrDefault(near);
                double step = LandMarchCosts.Cost(context.MoveType, near, goal, context.Terrain, context.Weather);
                if (!double.IsFinite(step) || step <= 0)
                {
                    continue;
                }

                if (cost + step <= budget)
                {
                    found.Add(goal);
                    foundSet.Add(goal);
                    break;
                }
            }
        }
    }
}
