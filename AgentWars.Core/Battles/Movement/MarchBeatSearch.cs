using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles.Movement;

/// <summary>A route found by the search over beats.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMarchBeatRoute</c>.</para>
/// <para>When to use: Returned by <see cref="MarchBeatSearch.Search"/>.</para>
/// <para>Expected outcome: Parallel lists of cells and the beat in which each is reached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Path">The cells from the start to the goal.</param>
/// <param name="BeatByIndex">The beat of each cell of the path, from 1.</param>
/// <param name="ArrivalBeat">The beat in which the goal is reached.</param>
/// <param name="ArrivalSpent">The points spent in that beat.</param>
/// <param name="UsesTerrainBonus">Whether any step was a terrain bonus stop.</param>
public sealed record MarchBeatRoute(ImmutableArray<HexCell> Path, ImmutableArray<int> BeatByIndex, int ArrivalBeat, double ArrivalSpent, bool UsesTerrainBonus);

/// <summary>The march search that counts beats, and the choice between a bonus stop and a detour.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalMarchBeatSearch.ts</c>. A terrain bonus stop uses the rest of its beat, so the cheapest path by points is not always the fastest by beats. This search orders states by beat and then by points spent.</para>
/// <para>When to use: By <see cref="MarchPlanner.Plan"/> when the mover has a terrain bonus category.</para>
/// <para>Expected outcome: Pure functions of the march context.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MarchBeatSearch
{
    /// <summary>Searches the fastest route by beats.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>searchTacticalMarchBeats</c>. A step that fits the beat adds its price, a step that does not starts the next beat, and a bonus stop fills the beat.</para>
    /// <para>When to use: By <see cref="PreferFasterTerrainBonus"/>, once with and once without bonus stops.</para>
    /// <para>Expected outcome: The route, or null for a budget under 1, the same cell, a cell outside the set or no route.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march. Its ends give the start and the goal.</param>
    /// <param name="budget">The movement points of a beat.</param>
    /// <param name="allowBonusStops">Whether terrain bonus stops may be used.</param>
    public static MarchBeatRoute? Search(MarchStepContext context, double budget, bool allowBonusStops)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Searching a march by beats, bonus stops {0}", allowBonusStops);
        HexCell from = context.Ends.Start;
        HexCell to = context.Ends.Goal ?? throw new ArgumentException("A beat search needs a goal.", nameof(context));
        if (!(budget >= 1) || from == to || !context.Set.Contains(from) || !context.Set.Contains(to))
        {
            return null;
        }

        MarchStepContext step = context with { TerrainBonusCategory = allowBonusStops ? context.TerrainBonusCategory : null };
        bool isLand = EnterCosts.IsLand(context.MoveType);
        LandState KeyOf(HexCell cell, HexCell? previous) => new(cell, isLand ? previous : null);
        double PriorityOf(State state) => (state.Beat * (budget + 1)) + state.Spent;
        var states = new Dictionary<LandState, State>();
        var heap = new NumericMinHeap<LandState>();
        LandState startKey = KeyOf(from, null);
        var start = new State(from, null, null, 1, 0, false);
        states[startKey] = start;
        heap.Push(startKey, PriorityOf(start));
        while (heap.Pop() is { } node)
        {
            if (!states.TryGetValue(node.Payload, out State? state) || node.D != PriorityOf(state))
            {
                continue;
            }

            if (state.Cell == to)
            {
                return RouteOf(states, node.Payload);
            }

            foreach (HexCell near in context.NeighborsOf(state.Cell))
            {
                MarchStepClass stepClass = MarchStepCost.Classify(step, state.Cell, state.Previous, near);
                if (Advance(state, stepClass, budget) is not { } next)
                {
                    continue;
                }

                LandState key = KeyOf(near, state.Cell);
                var candidate = new State(near, state.Cell, node.Payload, next.Beat, next.Spent, state.UsesBonus || stepClass.Kind == MarchStepKind.TerrainBonusStop);
                if (states.TryGetValue(key, out State? existing) && PriorityOf(existing) <= PriorityOf(candidate))
                {
                    continue;
                }

                states[key] = candidate;
                heap.Push(key, PriorityOf(candidate));
            }
        }

        return null;
    }

    /// <summary>Replaces a plan with a terrain bonus plan when that arrives in fewer beats.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>preferFasterTerrainBonusMarch</c>: only a plan that is unreachable now or has no path may improve, only when the footprint holds a cell of the bonus category, and only when the bonus route really uses a stop and is strictly faster than the route without stops.</para>
    /// <para>When to use: By <see cref="MarchPlanner.Plan"/> for a mover with a bonus category.</para>
    /// <para>Expected outcome: The given plan, or the bonus plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">The plan found without stops.</param>
    /// <param name="context">The march.</param>
    /// <param name="budget">The movement points of a beat.</param>
    public static MarchPlan PreferFasterTerrainBonus(MarchPlan plan, MarchStepContext context, double budget)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(context);
        if (context.TerrainBonusCategory is not { } category || !(budget >= 1))
        {
            return plan;
        }

        bool mayImprove = (plan.Reachable && !plan.ReachableThisTurn) || plan.Failure == MarchFailure.NoPath;
        if (!mayImprove || !FootprintHasBonusCell(context, category))
        {
            return plan;
        }

        MarchBeatRoute? withStops = Search(context, budget, true);
        if (withStops is not { UsesTerrainBonus: true })
        {
            return plan;
        }

        MarchBeatRoute? withoutStops = Search(context, budget, false);
        if (withoutStops is not null && withoutStops.ArrivalBeat <= withStops.ArrivalBeat)
        {
            return plan;
        }

        return PlanOf(withStops, budget);
    }

    /// <summary>One search state: a cell, the cell before it, and the beat and points reached.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>BeatSearchState</c>.</para>
    /// <para>When to use: By the search only.</para>
    /// <para>Expected outcome: A value with its parent state's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Cell">The cell.</param>
    /// <param name="Previous">The cell before it.</param>
    /// <param name="Parent">The key of the state it came from.</param>
    /// <param name="Beat">The beat, from 1.</param>
    /// <param name="Spent">The points spent in that beat.</param>
    /// <param name="UsesBonus">Whether a terrain bonus stop was used on the way.</param>
    private sealed record State(HexCell Cell, HexCell? Previous, LandState? Parent, int Beat, double Spent, bool UsesBonus);

    /// <summary>Moves a beat position along one step.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>advanceBeatPosition</c>.</para>
    /// <para>When to use: By the search only.</para>
    /// <para>Expected outcome: The new beat and points spent, or null for a blocked step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The position before the step.</param>
    /// <param name="step">The class of the step.</param>
    /// <param name="budget">The movement points of a beat.</param>
    private static (int Beat, double Spent)? Advance(State from, MarchStepClass step, double budget)
    {
        if (step.Kind == MarchStepKind.Blocked)
        {
            return null;
        }

        if (step.Kind == MarchStepKind.TerrainBonusStop)
        {
            return from.Spent < budget ? (from.Beat, budget) : (from.Beat + 1, budget);
        }

        if (from.Spent + step.Cost <= budget)
        {
            return (from.Beat, from.Spent + step.Cost);
        }

        return from.Spent == 0 ? (from.Beat, budget) : (from.Beat + 1, Math.Min(step.Cost, budget));
    }

    /// <summary>Builds the route that ends at a goal state.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>beatRouteFromStates</c>.</para>
    /// <para>When to use: By the search only.</para>
    /// <para>Expected outcome: The route, start first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="states">Every state found.</param>
    /// <param name="goalKey">The key of the goal state.</param>
    private static MarchBeatRoute RouteOf(Dictionary<LandState, State> states, LandState goalKey)
    {
        List<State> reversed = [];
        for (LandState? key = goalKey; key is { } at;)
        {
            State state = states[at];
            reversed.Add(state);
            key = state.Parent;
        }

        reversed.Reverse();
        State goal = reversed[^1];
        return new MarchBeatRoute([.. reversed.Select(state => state.Cell)], [.. reversed.Select(state => state.Beat)], goal.Beat, goal.Spent, goal.UsesBonus);
    }

    /// <summary>Tells whether the set holds a cell that a terrain bonus stop could use.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>footprintHasTerrainBonusCell</c>: a cell of the category that is neither urban nor rubble.</para>
    /// <para>When to use: By <see cref="PreferFasterTerrainBonus"/> only.</para>
    /// <para>Expected outcome: True when some cell qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="category">The bonus category.</param>
    private static bool FootprintHasBonusCell(MarchStepContext context, TacticalMovementCategory category) =>
        context.Set.Cells.Any(cell => !context.Terrain.Flags.Urban.Contains(cell) && !context.Terrain.Flags.Rubble.Contains(cell) && context.Terrain.CategoryAt(cell) == category);

    /// <summary>Turns a beat route into a plan.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>marchPlanFromBeatRoute</c>: the cost is the full beats before arrival times the budget plus the points of the last, and the stop is the last cell of the first beat.</para>
    /// <para>When to use: By <see cref="PreferFasterTerrainBonus"/> only.</para>
    /// <para>Expected outcome: A reachable plan that uses the bonus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="route">The route.</param>
    /// <param name="budget">The movement points of a beat.</param>
    private static MarchPlan PlanOf(MarchBeatRoute route, double budget)
    {
        int firstStop = route.BeatByIndex.LastIndexOf(1);
        return new MarchPlan { Reachable = true, ReachableThisTurn = route.ArrivalBeat == 1, TotalCost = ((route.ArrivalBeat - 1) * budget) + route.ArrivalSpent, Path = route.Path, StopCell = route.Path[firstStop], ConsumedFullPath = route.ArrivalBeat == 1, Failure = null, UsesTerrainBonus = true };
    }
}
