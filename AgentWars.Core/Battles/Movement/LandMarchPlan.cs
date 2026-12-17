using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The cheapest land path of a march and its summed price.</summary>
/// <remarks>
/// <para>Purpose: The reference's result of <c>planInfantryArmorLandContinuityMarch</c>.</para>
/// <para>When to use: Read from <see cref="LandMarchPlan.Cheapest"/>.</para>
/// <para>Expected outcome: A path of at least two cells that starts at the start and ends at the goal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Path">The cells from the start to the goal.</param>
/// <param name="TotalCost">The movement points of the whole path.</param>
public sealed record LandPath(ImmutableArray<HexCell> Path, double TotalCost);

/// <summary>The cheapest path of an infantry or armor march, and notes on why each step cost what it did.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>planInfantryArmorLandContinuityMarch</c>, <c>summarizeLandMarchStepLegalityAlongPath</c> and <c>buildLandMarchStepLegalityDetailAlongPath</c> in <c>tacticalLandMarchContinuity.ts</c>. The search works on states of a cell and the cell before it, because a line or blocked ground can change the price of the next step.</para>
/// <para>When to use: By the march planner for land units, and by the order checks when they report a refused march.</para>
/// <para>Expected outcome: Pure functions of the march context.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LandMarchPlan
{
    /// <summary>Finds the cheapest path between two cells.</summary>
    /// <remarks>
    /// <para>Purpose: A Dijkstra search by state with the reference's heap, so equal prices come out in the reference's order. The goal state with the least price wins, the first one found on a tie.</para>
    /// <para>When to use: When a land march is planned.</para>
    /// <para>Expected outcome: The path and its price, or null when the goal cannot be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march. Its ends give the start and the goal.</param>
    public static LandPath? Cheapest(MarchStepContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Planning a land march by state");
        HexCell from = context.Ends.Start;
        HexCell to = context.Ends.Goal ?? throw new ArgumentException("A land march plan needs a goal.", nameof(context));
        var distance = new OrderedDictionary<LandState, double>();
        var parent = new Dictionary<LandState, LandState?>();
        var heap = new NumericMinHeap<LandState>();
        var neighbors = new Dictionary<HexCell, ImmutableArray<HexCell>>();
        var prices = new Dictionary<HexCell, double>();
        var first = new LandState(from, null);
        distance[first] = 0;
        parent[first] = null;
        heap.Push(first, 0);
        while (heap.Pop() is { } node)
        {
            (LandState state, double d) = node;
            if (d != distance[state])
            {
                continue;
            }

            // The first goal state to leave the heap has the lowest cost, and every goal state of that cost already
            // has it with its final parent, because only cheaper states can lower a cost. Searching on could only add
            // dearer states, so stopping here picks the same goal state as the reference's full search below.
            if (state.Cell == to)
            {
                break;
            }

            if (!neighbors.TryGetValue(state.Cell, out ImmutableArray<HexCell> around))
            {
                around = context.NeighborsOf(state.Cell);
                neighbors[state.Cell] = around;
            }

            foreach (HexCell near in around)
            {
                if (!LandMarchCosts.Relaxes(context.MoveType, context.Terrain, state, near, context.Ends))
                {
                    continue;
                }

                // The price of a land step depends only on the cell it enters, so each cell is priced once a search.
                if (!prices.TryGetValue(near, out double step))
                {
                    step = LandMarchCosts.Cost(context.MoveType, state.Cell, near, context.Terrain, context.Weather);
                    prices[near] = step;
                }

                if (!double.IsFinite(step) || step <= 0)
                {
                    continue;
                }

                double next = d + step;
                var key = new LandState(near, state.Cell);
                if (distance.TryGetValue(key, out double known) && next >= known)
                {
                    continue;
                }

                distance[key] = next;
                parent[key] = state;
                heap.Push(key, next);
            }
        }

        LandState? best = null;
        double total = double.PositiveInfinity;
        foreach ((LandState state, double cost) in distance)
        {
            if (state.Cell == to && cost < total)
            {
                total = cost;
                best = state;
            }
        }

        if (best is not { } goal || !double.IsFinite(total))
        {
            return null;
        }

        ImmutableArray<HexCell>? path = Reconstruct(parent, from, to, goal);
        return path is { Length: >= 2 } ? new LandPath(path.Value, total) : null;
    }

    /// <summary>Writes one token for each step of a path, saying what its price came from.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>summarizeLandMarchStepLegalityAlongPath</c>: <c>category→reason</c> for each step, joined by commas, and the first seven and last six with an ellipsis when there are more than 14.</para>
    /// <para>When to use: When a refused march is reported.</para>
    /// <para>Expected outcome: Null for a path shorter than two cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="path">The cells of the path.</param>
    public static string? SummarizeLegality(MarchStepContext context, IReadOnlyList<HexCell> path)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(path);
        if (path.Count < 2)
        {
            return null;
        }

        string[] tokens = [.. Steps(context, path).Select(step => $"{CategoryName(step.Category)}→{ReasonName(step.Reason)}")];
        return tokens.Length <= 14
            ? string.Join(',', tokens)
            : $"{string.Join(',', tokens[..7])}…{string.Join(',', tokens[^6..])}";
    }

    /// <summary>Lists the classification of each step of a path.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildLandMarchStepLegalityDetailAlongPath</c>.</para>
    /// <para>When to use: When a refused march is logged in detail.</para>
    /// <para>Expected outcome: One entry for each step, or null for a path shorter than two cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="path">The cells of the path.</param>
    public static List<(HexCell From, HexCell To, LandEnterStep Step)>? LegalityDetail(MarchStepContext context, IReadOnlyList<HexCell> path)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(path);
        if (path.Count < 2)
        {
            return null;
        }

        return [.. Steps(context, path).Select((step, index) => (path[index], path[index + 1], step))];
    }

    /// <summary>Gives the reference's text for a movement category.</summary>
    /// <remarks>
    /// <para>Purpose: The summary prints the category name in lower case.</para>
    /// <para>When to use: By <see cref="SummarizeLegality"/> and tests.</para>
    /// <para>Expected outcome: The name such as <c>forests</c> or <c>coastal</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="category">The category.</param>
    public static string CategoryName(Terrain.TacticalMovementCategory category) => category.ToString().ToLowerInvariant();

    /// <summary>Gives the reference's text for a step reason.</summary>
    /// <remarks>
    /// <para>Purpose: The summary prints the reason as <c>rubble</c>, <c>urban</c>, <c>transport_plains</c>, <c>transport_blocking</c> or <c>base</c>.</para>
    /// <para>When to use: By <see cref="SummarizeLegality"/> and tests.</para>
    /// <para>Expected outcome: The reference's word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    public static string ReasonName(LandEnterReason reason) => reason switch
    {
        LandEnterReason.Rubble => "rubble",
        LandEnterReason.Urban => "urban",
        LandEnterReason.TransportPlains => "transport_plains",
        LandEnterReason.TransportBlocking => "transport_blocking",
        _ => "base",
    };

    /// <summary>Classifies each step of a path.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the loop of the two reports.</para>
    /// <para>When to use: By the report methods only.</para>
    /// <para>Expected outcome: One classification for each pair of neighbors on the path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="path">The cells of the path.</param>
    private static IEnumerable<LandEnterStep> Steps(MarchStepContext context, IReadOnlyList<HexCell> path) =>
        Enumerable.Range(1, path.Count - 1).Select(index => LandMarchCosts.Classify(context.MoveType, path[index - 1], path[index], context.Terrain, context.Weather));

    /// <summary>Walks the parents back from the goal state to the start.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>reconstructLandPath</c>.</para>
    /// <para>When to use: By <see cref="Cheapest"/> only.</para>
    /// <para>Expected outcome: The cells from the start to the goal, or null when the walk does not end at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The parent of each state.</param>
    /// <param name="from">The start.</param>
    /// <param name="to">The goal.</param>
    /// <param name="goal">The goal state.</param>
    private static ImmutableArray<HexCell>? Reconstruct(Dictionary<LandState, LandState?> parent, HexCell from, HexCell to, LandState goal)
    {
        List<HexCell> reversed = [];
        LandState? current = goal;
        while (current is { } state)
        {
            reversed.Add(state.Cell);
            if (state.Cell == from)
            {
                break;
            }

            current = parent.GetValueOrDefault(state);
        }

        if (reversed.Count == 0 || reversed[^1] != from)
        {
            return null;
        }

        reversed.Reverse();
        return reversed[^1] == to ? [.. reversed] : null;
    }
}
