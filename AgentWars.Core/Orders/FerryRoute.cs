using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Orders;

/// <summary>The answer of a ferry route search.</summary>
/// <remarks>
/// <para>Purpose: Holds the path of airports, or the reason there is none.</para>
/// <para>When to use: Returned by <see cref="FerryRoutes.Find"/>.</para>
/// <para>Expected outcome: Either a path with at least two hexes or a reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Path">The hexes from the origin to the destination, or empty.</param>
/// <param name="Reason">The refusal, or null when a route was found.</param>
public readonly record struct FerryRoute(ImmutableArray<HexCell> Path, string? Reason)
{
    /// <summary>Tells whether a route was found.</summary>
    /// <remarks>
    /// <para>Purpose: Reads better than a null test.</para>
    /// <para>When to use: After a search.</para>
    /// <para>Expected outcome: True when there is no reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Reachable => Reason is null;

    /// <summary>Makes a route.</summary>
    /// <remarks>
    /// <para>Purpose: The success answer.</para>
    /// <para>When to use: By <see cref="FerryRoutes"/>.</para>
    /// <para>Expected outcome: A route with the path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path.</param>
    internal static FerryRoute Found(ImmutableArray<HexCell> path) => new(path, null);

    /// <summary>Makes a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: The failure answer.</para>
    /// <para>When to use: By <see cref="FerryRoutes"/>.</para>
    /// <para>Expected outcome: A route with a reason and no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    internal static FerryRoute Refused(string reason) => new([], reason);
}
