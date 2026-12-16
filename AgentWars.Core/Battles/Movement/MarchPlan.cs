using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Battles.Movement;

/// <summary>Why a march plan found no way.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMarchPlanFailureReason</c>.</para>
/// <para>When to use: Read from a <see cref="MarchPlan"/>.</para>
/// <para>Expected outcome: Set only for a plan that could not be made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MarchFailure
{
    /// <summary>The start and the goal are the same cell.</summary>
    /// <remarks>
    /// <para>Purpose: Reserved as in the reference, which lists the reason but gives a zero-cost plan for this case.</para>
    /// <para>When to use: Never set by the port's planner.</para>
    /// <para>Expected outcome: Not seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SameCell,

    /// <summary>The start or the goal is outside the cells the mover may use.</summary>
    /// <remarks>
    /// <para>Purpose: A march cannot leave the battle area, or enter a cell another side fortified.</para>
    /// <para>When to use: Read from a plan.</para>
    /// <para>Expected outcome: Printed as <c>outside_footprint</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OutsideFootprint,

    /// <summary>No path exists, or a step on it cannot be priced.</summary>
    /// <remarks>
    /// <para>Purpose: Blocked ground, water for infantry, or a goal cut off.</para>
    /// <para>When to use: Read from a plan.</para>
    /// <para>Expected outcome: Printed as <c>no_path</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoPath,

    /// <summary>The mover is an air unit, which does not march.</summary>
    /// <remarks>
    /// <para>Purpose: Air units strike and ferry, and do not use the march system.</para>
    /// <para>When to use: Read from a plan.</para>
    /// <para>Expected outcome: Printed as <c>air_no_march</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirNoMarch,
}

/// <summary>The result of planning a march.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMarchPlanResult</c>.</para>
/// <para>When to use: Returned by <see cref="MarchPlanner.Plan"/> and read by the order checks, the tools and the human's preview.</para>
/// <para>Expected outcome: A value. A path is set whenever the goal can be reached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reachable">Whether the goal can be reached at all.</param>
/// <param name="ReachableThisTurn">Whether it can be reached within this beat's budget.</param>
/// <param name="TotalCost">The movement points of the whole path, or infinity.</param>
/// <param name="Path">The cells from the start to the goal, or null.</param>
/// <param name="StopCell">The cell where this beat's move ends.</param>
/// <param name="ConsumedFullPath">Whether the stop is the goal.</param>
/// <param name="Failure">Why there is no path, or null.</param>
/// <param name="UsesTerrainBonus">Whether the path uses a terrain bonus stop.</param>
public sealed record MarchPlan(
    bool Reachable,
    bool ReachableThisTurn,
    double TotalCost,
    ImmutableArray<HexCell>? Path,
    HexCell StopCell,
    bool ConsumedFullPath,
    MarchFailure? Failure,
    bool UsesTerrainBonus)
{
    /// <summary>Gives the plan of a march that cannot be made.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>unreachedTacticalMarch</c> and its shape for the other failures.</para>
    /// <para>When to use: By the planner.</para>
    /// <para>Expected outcome: Not reachable, stopping at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The start of the march.</param>
    /// <param name="failure">The reason.</param>
    public static MarchPlan Unreached(HexCell from, MarchFailure failure) =>
        new(false, false, double.PositiveInfinity, null, from, false, failure, false);
}
