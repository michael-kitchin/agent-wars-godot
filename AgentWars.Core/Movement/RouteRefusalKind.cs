namespace AgentWars.Core.Movement;

/// <summary>The kinds of reason that a refused route gives.</summary>
/// <remarks>
/// <para>Purpose: A screen can word a refusal without reading the planner's texts.</para>
/// <para>When to use: With <see cref="RouteRefusals.Classify"/>.</para>
/// <para>Expected outcome: One value for every text the route planner gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RouteRefusalKind
{
    /// <summary>A text that is not one of the planner's route refusals.</summary>
    Other,

    /// <summary>The destination's terrain is why the unit cannot go there: no land mass for a land unit, or pure land for a ship.</summary>
    Terrain,

    /// <summary>No route exists, or the destination is off the map.</summary>
    Unreachable,
}
