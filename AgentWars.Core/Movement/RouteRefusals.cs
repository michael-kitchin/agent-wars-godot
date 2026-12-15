namespace AgentWars.Core.Movement;

/// <summary>Sorts the planner's refusal texts into kinds.</summary>
/// <remarks>
/// <para>Purpose: The reference's hover hint names the hovered terrain when the terrain is the reason, and says Unreachable otherwise. This class tells the two apart from the planner's own texts, so no screen keeps a second copy of them.</para>
/// <para>When to use: On the text of a refused march, in the order's refusal.</para>
/// <para>Expected outcome: The kind that the reference's hint would name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RouteRefusals
{
    /// <summary>Gives the kind of a refusal text.</summary>
    /// <remarks>
    /// <para>Purpose: A land unit sent to a hex without a land mass, and a ship sent onto pure land, are blocked by the terrain. A missing route and an off-map destination are unreachable.</para>
    /// <para>When to use: On the text that a march's refusal carries.</para>
    /// <para>Expected outcome: The kind, or <see cref="RouteRefusalKind.Other"/> for any other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refusal">The refusal text.</param>
    /// <returns>The kind.</returns>
    public static RouteRefusalKind Classify(string? refusal)
    {
        if (string.IsNullOrEmpty(refusal))
        {
            return RouteRefusalKind.Other;
        }

        if (refusal.EndsWith(RouteMessages.HintNoLandMass, StringComparison.Ordinal) || refusal.EndsWith(RouteMessages.HintDestinationLand, StringComparison.Ordinal))
        {
            return RouteRefusalKind.Terrain;
        }

        return refusal.StartsWith(RouteMessages.NoPath, StringComparison.Ordinal) || string.Equals(refusal, RouteMessages.OffMap, StringComparison.Ordinal)
            ? RouteRefusalKind.Unreachable
            : RouteRefusalKind.Other;
    }
}
