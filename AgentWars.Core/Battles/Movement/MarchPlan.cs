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
public sealed record MarchPlan
{
    /// <summary>Whether the goal can be reached at all, in any number of beats.</summary>
    /// <remarks>
    /// <para>Purpose: Separates a march that is out of range from one that only takes longer than a beat.</para>
    /// <para>When to use: Set by <see cref="MarchPlanner"/> and <see cref="MarchBeatSearch"/>; read by the order checks in <see cref="Beats.MovementOutcomes"/> and by the route estimates.</para>
    /// <para>Expected outcome: True when a path exists; false with a <see cref="Failure"/> otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Reachable { get; init; }

    /// <summary>Whether the goal can be reached within this beat's movement budget.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander tools and the march estimate whether the unit arrives this beat.</para>
    /// <para>When to use: Set by <see cref="MarchPlanner"/> and <see cref="MarchBeatSearch"/>; read by the battle route tool, the march estimate and <see cref="MarchBeatSearch"/>.</para>
    /// <para>Expected outcome: True when the whole path fits in the budget; false when the march needs more beats or cannot be made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ReachableThisTurn { get; init; }

    /// <summary>The movement points of the whole path.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the number of beats a march needs and the cost that the best-effort search compares.</para>
    /// <para>When to use: Set by <see cref="MarchPlanner"/> and <see cref="MarchBeatSearch"/>; read by <see cref="Beats.MovementOutcomes"/>, the march estimate and the battle route tool.</para>
    /// <para>Expected outcome: Movement points, zero when the start is the goal; positive infinity when the goal cannot be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double TotalCost { get; init; }

    /// <summary>The cells from the start to the goal.</summary>
    /// <remarks>
    /// <para>Purpose: Is the route the unit follows and the preview draws.</para>
    /// <para>When to use: Set by <see cref="MarchPlanner"/> and <see cref="MarchBeatSearch"/>; read by <see cref="Beats.MarchStops"/>, the route tools and the human's preview.</para>
    /// <para>Expected outcome: The start first and the goal last, one cell when the start is the goal; null when the goal cannot be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HexCell>? Path { get; init; }

    /// <summary>The cell where this beat's move ends.</summary>
    /// <remarks>
    /// <para>Purpose: Is where the unit stands after the beat, which the movement outcome applies.</para>
    /// <para>When to use: Set by <see cref="MarchPlanner"/> and <see cref="MarchBeatSearch"/>; read by <see cref="Beats.MovementOutcomes"/> and <see cref="Beats.MarchStops"/>.</para>
    /// <para>Expected outcome: The last cell of the path the budget pays for; the start when the march cannot be made or no step fits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell StopCell { get; init; }

    /// <summary>Whether this beat's move ends on the goal.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a human's march whether it is finished or goes on in later beats.</para>
    /// <para>When to use: Set by <see cref="MarchPlanner"/> and <see cref="MarchBeatSearch"/>; read by <see cref="Beats.MarchStops"/>.</para>
    /// <para>Expected outcome: True when the stop cell is the goal; false when the march stops short or cannot be made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ConsumedFullPath { get; init; }

    /// <summary>Why the march has no path.</summary>
    /// <remarks>
    /// <para>Purpose: Names the reason the order checks and the tools give for a refused march, and lets the best-effort search try a march with no path.</para>
    /// <para>When to use: Set by <see cref="Unreached"/> and left null by the planners for a found path; read by <see cref="Beats.MovementOutcomes"/> and <see cref="MarchBeatSearch"/>.</para>
    /// <para>Expected outcome: Null for a reachable goal; otherwise the reason, such as no path or an air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MarchFailure? Failure { get; init; }

    /// <summary>Whether the path stops on terrain-bonus ground to march faster over several beats.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a plan that <see cref="MarchBeatSearch"/> preferred over the plain plan because the unit's terrain bonus makes it faster.</para>
    /// <para>When to use: Set by <see cref="MarchPlanner"/> and <see cref="MarchBeatSearch"/>; read by tests.</para>
    /// <para>Expected outcome: True only for a plan from the terrain-bonus search; false for a plain plan and an unreached one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool UsesTerrainBonus { get; init; }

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
        new() { Reachable = false, ReachableThisTurn = false, TotalCost = double.PositiveInfinity, Path = null, StopCell = from, ConsumedFullPath = false, Failure = failure, UsesTerrainBonus = false };
}
