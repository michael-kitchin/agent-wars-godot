using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The march planner of a battle: the cheapest path of a mover, and where it stops this beat.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalMovementPlanner.ts</c>. Infantry and armor use the land search by state, naval units a plain search over the cells they may enter, and air units do not march.</para>
/// <para>When to use: By the order checks, the legal destinations of a human, the tools of a model and the playback of a beat.</para>
/// <para>Expected outcome: Pure functions of the march context and budget.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MarchPlanner
{
    /// <summary>Plans a march from the context's start to its goal.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>planTacticalMarch</c>: the plan without terrain bonus stops, replaced by a faster bonus plan when the mover has a bonus category.</para>
    /// <para>When to use: When a march is checked or previewed.</para>
    /// <para>Expected outcome: A plan whose first stop never stays on the start while the budget is positive and the path has two cells.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the context has no goal.</para>
    /// </remarks>
    /// <param name="context">The march. Its ends give the start and the goal.</param>
    /// <param name="budget">The movement points of the beat.</param>
    public static MarchPlan Plan(MarchStepContext context, double budget)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Planning a march of {0} with a budget of {1}", context.MoveType, budget);
        MarchPlan plan = WithoutTerrainBonus(context, budget);
        return context.TerrainBonusCategory is null ? plan : MarchBeatSearch.PreferFasterTerrainBonus(plan, context, budget);
    }

    /// <summary>Tells whether a naval unit has a neighbor it could sail to.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalNavalHasMovableNeighborInFootprint</c>.</para>
    /// <para>When to use: When the human's move targets or a model's tool report whether a ship can move at all.</para>
    /// <para>Expected outcome: True when some neighbor inside the set has a positive finite naval enter price.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The ship's cell.</param>
    /// <param name="set">The cells the ship may use.</param>
    /// <param name="terrain">The battle's terrain.</param>
    public static bool NavalHasMovableNeighbor(HexCell from, MarchSet set, TacticalTerrain terrain)
    {
        ArgumentNullException.ThrowIfNull(set);
        return RoadRailLinks.Neighbors(from).Where(set.Contains).Any(near =>
        {
            double cost = MarchStepCost.NavalEnterCost(from, near, terrain);
            return double.IsFinite(cost) && cost > 0;
        });
    }

    /// <summary>Lists the cells a ship or other non-land unit can reach within a budget.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>collectSimpleEnterCostReachableWithinBudget</c>: a search over cells with the enter price of each, in the order the cells were first reached, then the terrain bonus stops.</para>
    /// <para>When to use: By the legal destinations of a naval sub-unit.</para>
    /// <para>Expected outcome: Distinct cells, never the start. Empty when the start is outside the set or the budget is under 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march. Its start is the mover's cell.</param>
    /// <param name="budget">The movement points of the beat.</param>
    public static List<HexCell> SimpleReach(MarchStepContext context, int budget)
    {
        ArgumentNullException.ThrowIfNull(context);
        HexCell from = context.Ends.Start;
        if (!context.Set.Contains(from) || budget < 1)
        {
            return [];
        }

        var distance = new OrderedDictionary<HexCell, double> { [from] = 0 };
        var heap = new NumericMinHeap<HexCell>();
        heap.Push(from, 0);
        while (heap.Pop() is { } node)
        {
            (HexCell cell, double d) = node;
            if (d != distance[cell] || d > budget)
            {
                continue;
            }

            foreach (HexCell near in context.NeighborsOf(cell))
            {
                double step = EnterCost(context, near, cell);
                if (!double.IsFinite(step) || step <= 0 || d + step > budget)
                {
                    continue;
                }

                double next = d + step;
                if (!distance.TryGetValue(near, out double known) || next < known)
                {
                    distance[near] = next;
                    heap.Push(near, next);
                }
            }
        }

        List<HexCell> found = [.. distance.Where(pair => pair.Key != from && pair.Value <= budget).Select(pair => pair.Key)];
        if (context.TerrainBonusCategory is null)
        {
            return found;
        }

        IEnumerable<(HexCell, double, HexCell?)> reached = distance.Select(pair => (pair.Key, pair.Value, (HexCell?)null));
        return [.. found, .. MarchStepCost.BonusStopsFromReached(context, reached, found.ToHashSet(), budget)];
    }

    /// <summary>Gives the enter price of a cell for a march step.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>enterCostForHex</c>: naval by the naval rule, land units by the land rule, and any other type by its raw price with the weather applied.</para>
    /// <para>When to use: By the naval search and <see cref="SimpleReach"/>.</para>
    /// <para>Expected outcome: A price, or infinity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="cell">The cell to enter.</param>
    /// <param name="from">The cell the step leaves, or null.</param>
    private static double EnterCost(MarchStepContext context, HexCell cell, HexCell? from)
    {
        if (context.MoveType == UnitType.Naval)
        {
            return MarchStepCost.NavalEnterCost(from, cell, context.Terrain);
        }

        if (EnterCosts.IsLand(context.MoveType) && from is { } origin)
        {
            return LandMarchCosts.Cost(context.MoveType, origin, cell, context.Terrain, context.Weather);
        }

        TacticalMovementCategory category = context.Terrain.CategoryAt(cell);
        double baseCost = EnterCosts.Of(context.MoveType, category);
        if (EnterCosts.IsLand(context.MoveType) && context.Terrain.Flags.Urban.Contains(cell))
        {
            return 1;
        }

        return context.Weather.OpenGroundCost(context.MoveType, category, baseCost);
    }

    /// <summary>Plans a march without terrain bonus stops.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>planTacticalMarchWithoutTerrainBonus</c>.</para>
    /// <para>When to use: By <see cref="Plan"/> only.</para>
    /// <para>Expected outcome: A plan, or one of the failures of <see cref="MarchFailure"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="budget">The movement points of the beat.</param>
    private static MarchPlan WithoutTerrainBonus(MarchStepContext context, double budget)
    {
        HexCell from = context.Ends.Start;
        HexCell to = context.Ends.Goal ?? throw new ArgumentException("A march plan needs a goal.", nameof(context));
        if (context.MoveType == UnitType.Air)
        {
            return MarchPlan.Unreached(from, MarchFailure.AirNoMarch);
        }

        if (from == to)
        {
            return new MarchPlan { Reachable = true, ReachableThisTurn = true, TotalCost = 0, Path = [from], StopCell = to, ConsumedFullPath = true, Failure = null, UsesTerrainBonus = false };
        }

        if (!context.Set.Contains(from) || !context.Set.Contains(to))
        {
            return MarchPlan.Unreached(from, MarchFailure.OutsideFootprint);
        }

        if (EnterCosts.IsLand(context.MoveType))
        {
            LandPath? land = LandMarchPlan.Cheapest(context);
            return land is null ? MarchPlan.Unreached(from, MarchFailure.NoPath) : Walk(land.Path, land.TotalCost, budget, step => LandMarchCosts.Cost(context.MoveType, land.Path[step - 1], land.Path[step], context.Terrain, context.Weather), from);
        }

        return Naval(context, budget);
    }

    /// <summary>Plans a march of a unit that is not infantry or armor.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's search over cells for naval units.</para>
    /// <para>When to use: By <see cref="WithoutTerrainBonus"/> only.</para>
    /// <para>Expected outcome: A plan, or no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="budget">The movement points of the beat.</param>
    private static MarchPlan Naval(MarchStepContext context, double budget)
    {
        HexCell from = context.Ends.Start;
        HexCell to = context.Ends.Goal ?? from;
        var distance = new Dictionary<HexCell, double> { [from] = 0 };
        var parent = new Dictionary<HexCell, HexCell?> { [from] = null };
        var heap = new NumericMinHeap<HexCell>();
        heap.Push(from, 0);
        while (heap.Pop() is { } node)
        {
            (HexCell cell, double d) = node;
            if (d != distance[cell])
            {
                continue;
            }

            if (cell == to)
            {
                break;
            }

            foreach (HexCell near in context.NeighborsOf(cell))
            {
                double step = EnterCost(context, near, cell);
                if (!double.IsFinite(step) || step <= 0)
                {
                    continue;
                }

                double next = d + step;
                if (!distance.TryGetValue(near, out double known) || next < known)
                {
                    distance[near] = next;
                    parent[near] = cell;
                    heap.Push(near, next);
                }
            }
        }

        if (!distance.TryGetValue(to, out double total) || !double.IsFinite(total))
        {
            return MarchPlan.Unreached(from, MarchFailure.NoPath);
        }

        ImmutableArray<HexCell>? path = Reconstruct(parent, from, to);
        if (path is not { Length: >= 2 } cells)
        {
            return MarchPlan.Unreached(from, MarchFailure.NoPath);
        }

        return Walk(cells, total, budget, step => EnterCost(context, cells[step], cells[step - 1]), from);
    }

    /// <summary>Finds where a beat's move ends along a path.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>firstStopIndexWithinBudget</c> and its caller: walk the steps while the sum stays within the budget, give up when a step cannot be priced, and always make one cell of progress when the budget is positive.</para>
    /// <para>When to use: By the land and naval plans.</para>
    /// <para>Expected outcome: A reachable plan, or no path when a step is unpriced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The cells of the path.</param>
    /// <param name="total">The price of the whole path.</param>
    /// <param name="budget">The movement points of the beat.</param>
    /// <param name="stepCost">Gives the price of the step that enters the cell at an index.</param>
    /// <param name="from">The start.</param>
    private static MarchPlan Walk(ImmutableArray<HexCell> path, double total, double budget, Func<int, double> stepCost, HexCell from)
    {
        double sum = 0;
        int stop = 0;
        for (int index = 1; index < path.Length; index++)
        {
            double cost = stepCost(index);
            if (!double.IsFinite(cost))
            {
                return MarchPlan.Unreached(from, MarchFailure.NoPath);
            }

            if (sum + cost > budget)
            {
                break;
            }

            sum += cost;
            stop = index;
        }

        if (budget > 0 && stop == 0 && path.Length >= 2)
        {
            stop = 1;
        }

        return new MarchPlan { Reachable = true, ReachableThisTurn = total <= budget, TotalCost = total, Path = path, StopCell = path[stop], ConsumedFullPath = stop >= path.Length - 1, Failure = null, UsesTerrainBonus = false };
    }

    /// <summary>Walks the parents back from the goal to the start.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>reconstructPath</c>.</para>
    /// <para>When to use: By <see cref="Naval"/> only.</para>
    /// <para>Expected outcome: The cells from the start to the goal, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The parent of each cell.</param>
    /// <param name="from">The start.</param>
    /// <param name="to">The goal.</param>
    private static ImmutableArray<HexCell>? Reconstruct(Dictionary<HexCell, HexCell?> parent, HexCell from, HexCell to)
    {
        if (!parent.ContainsKey(to))
        {
            return null;
        }

        List<HexCell> reversed = [];
        HexCell? current = to;
        while (current is { } cell)
        {
            reversed.Add(cell);
            if (cell == from)
            {
                break;
            }

            current = parent.GetValueOrDefault(cell);
        }

        if (reversed.Count == 0 || reversed[^1] != from)
        {
            return null;
        }

        reversed.Reverse();
        return [.. reversed];
    }
}
