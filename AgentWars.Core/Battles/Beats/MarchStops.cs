using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Where a march stops this beat, and the cells it passes to get there.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>{ stopH3, consumedFullPath, pathH3Prefix }</c>.</para>
/// <para>When to use: Returned by <see cref="MarchStops.FirstStop"/>.</para>
/// <para>Expected outcome: The stop is the start when the unit cannot move.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Stop">The cell where the march ends this beat.</param>
/// <param name="ConsumedFullPath">Whether the stop is the goal.</param>
/// <param name="Prefix">The cells from the start to the stop, or null when there is no path of two cells.</param>
public readonly record struct MarchStop(HexCell Stop, bool ConsumedFullPath, ImmutableArray<HexCell>? Prefix)
{
    /// <summary>Gets the cells from the stop to the goal, or null when the march does not go on.</summary>
    /// <remarks>
    /// <para>Purpose: The map draws the way of the beats after this one along the same path that the rules planned.</para>
    /// <para>When to use: For drawing only. No rule reads it.</para>
    /// <para>Expected outcome: At least two cells, the stop first and the goal last, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell>? Rest { get; init; }
}

/// <summary>The helpers the strategic rules use to read battle cells.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalRulesAdapter.ts</c> and <c>tacticalSpatialAdapter.ts</c>: the distance between battle cells and the first stop of a march.</para>
/// <para>When to use: By the order checks, the playback of a beat and the tools that preview a march.</para>
/// <para>Expected outcome: Pure functions of the battle and the cache.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MarchStops
{
    /// <summary>Counts the steps between two battle cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalGridDistance</c>, which refuses cells that are not of the battle's resolution.</para>
    /// <para>When to use: When a rule compares the distance of two battle cells with a range.</para>
    /// <para>Expected outcome: The number of steps.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when a cell is not of the tactical resolution or the cells are too far apart to measure.</para>
    /// </remarks>
    /// <param name="resolutions">The map's resolutions.</param>
    /// <param name="from">The first cell.</param>
    /// <param name="to">The second cell.</param>
    public static int GridDistance(MapResolutions resolutions, HexCell from, HexCell to)
    {
        ArgumentNullException.ThrowIfNull(resolutions);
        if (!resolutions.IsTacticalCell(from) || !resolutions.IsTacticalCell(to))
        {
            throw new ArgumentException("The distance needs two cells of the tactical resolution.");
        }

        return HexRange.Distance(from, to) ?? throw new ArgumentException("The cells are too far apart to measure.");
    }

    /// <summary>Tells whether two battle cells are within a number of steps.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalMarchWithinGridSteps</c>.</para>
    /// <para>When to use: When a rule needs the answer and not the distance.</para>
    /// <para>Expected outcome: True when the distance is at most the limit.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> as <see cref="GridDistance"/>.</para>
    /// </remarks>
    /// <param name="resolutions">The map's resolutions.</param>
    /// <param name="from">The first cell.</param>
    /// <param name="to">The second cell.</param>
    /// <param name="maxSteps">The most steps allowed.</param>
    public static bool Within(MapResolutions resolutions, HexCell from, HexCell to, int maxSteps) => GridDistance(resolutions, from, to) <= maxSteps;

    /// <summary>Finds where a march stops this beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalMarchFirstStopAlongPath</c>: the planner's first stop within the budget, and the path up to it. A budget of zero or less, or a goal that cannot be reached, leaves the unit where it is.</para>
    /// <para>When to use: When a march is previewed or played.</para>
    /// <para>Expected outcome: The stop, whether it is the goal, and the cells passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="query">The march. Its budget is the movement points of the beat.</param>
    public static MarchStop FirstStop(Battle battle, TacticalTerrain terrain, MarchPlanCache cache, MarchQuery query)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(query);
        GameLog.Trace("Finding the first stop of a march from {0} to {1}", query.From, query.To);
        if (query.Budget <= 0)
        {
            return new MarchStop(query.From, false, null);
        }

        MarchPlan plan = cache.Plan(battle, terrain, query);
        if (!plan.Reachable)
        {
            return new MarchStop(query.From, false, null);
        }

        ImmutableArray<HexCell>? prefix = null;
        ImmutableArray<HexCell>? rest = null;
        if (plan.Path is { Length: >= 2 } path && path.IndexOf(plan.StopCell) is var stopIndex and >= 0)
        {
            prefix = path[..(stopIndex + 1)];
            rest = stopIndex < path.Length - 1 ? path[stopIndex..] : null;
        }

        return new MarchStop(plan.StopCell, plan.ConsumedFullPath, prefix) { Rest = rest };
    }
}
