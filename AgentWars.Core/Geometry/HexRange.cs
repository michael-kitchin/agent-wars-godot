using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Geometry;

/// <summary>Distance, path and range between any two cells at one resolution, including pairs that H3 cannot measure.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>computeGridDistanceWithPathFallbackPure</c>, <c>computeGridPathCellsPure</c>, <c>isWithinGridRangePure</c> and <c>isWithinGridRangeSafe</c>. The reference keeps separate caches for distance, path and range, and the port keeps one: a search from each origin answers all three. A shared cache is safe, because H3 geometry never changes and the cache never affects an answer.</para>
/// <para>When to use: For any rule that needs a distance, a route or a range. Use <see cref="HexLines.Distance"/> where the reference calls <c>computeGridDistancePure</c> on purpose, without the search.</para>
/// <para>Expected outcome: Null when the cells have different resolutions, or when the destination is more than 64 steps away.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexRange
{
    /// <summary>The shared cache of searches.</summary>
    /// <remarks>
    /// <para>Purpose: Holds 256 origins or 200,000 cells, the reference's limits.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: One cache for the process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexSearchCache Cache = new(256, 200_000);

    /// <summary>Counts the steps between two cells, searching when H3 cannot measure them.</summary>
    /// <remarks>
    /// <para>Purpose: Asks <see cref="HexLines.Distance"/> first, then the shared search.</para>
    /// <para>When to use: Whenever a rule needs a distance on a map of any size.</para>
    /// <para>Expected outcome: The distance, or null when the cells differ in resolution or are more than 64 steps apart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The second cell.</param>
    public static int? Distance(HexCell origin, HexCell destination)
    {
        GameLog.Trace("Range distance from {0} to {1}", origin, destination);
        return MeasureDistance(origin, destination);
    }

    /// <summary>Finds a route of single steps between two cells.</summary>
    /// <remarks>
    /// <para>Purpose: Uses <see cref="HexLines.StraightPath"/> when it gives a path, which may end early from a pentagon, as in the reference, and the shared search otherwise.</para>
    /// <para>When to use: Whenever a rule needs the cells of a route.</para>
    /// <para>Expected outcome: The origin first, then each step, ending at the destination, or null when none is found within 64 steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The second cell.</param>
    public static ImmutableArray<HexCell>? Path(HexCell origin, HexCell destination)
    {
        GameLog.Trace("Range path from {0} to {1}", origin, destination);
        if (origin.Resolution != destination.Resolution)
        {
            return null;
        }

        ImmutableArray<HexCell>? straight = HexLines.StraightPath(origin, destination);
        return straight is { Length: > 0 } ? straight : Cache.Path(origin, destination);
    }

    /// <summary>Tells whether a destination is within a number of steps of an origin.</summary>
    /// <remarks>
    /// <para>Purpose: Compares <see cref="Distance"/> with the range. The reference falls back to disk membership when the distance is unknown, which is the same set for ranges up to 64, so this does the same for larger ranges.</para>
    /// <para>When to use: For attack, move and lift ranges.</para>
    /// <para>Expected outcome: True when the destination is within the range. False when it is not, including when the cells differ in resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The second cell.</param>
    /// <param name="maxRange">The largest distance that counts as within range.</param>
    public static bool IsWithin(HexCell origin, HexCell destination, int maxRange)
    {
        GameLog.Trace("Range check from {0} to {1} within {2}", origin, destination, maxRange);
        if (origin.Resolution != destination.Resolution)
        {
            return false;
        }

        if (MeasureDistance(origin, destination) is int distance)
        {
            return distance <= maxRange;
        }

        return maxRange > HexSearch.MaxDepth && HexGrid.DiskCells(origin, maxRange).Contains(destination);
    }

    /// <summary>Measures a distance without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the public methods share one measurement.</para>
    /// <para>When to use: Only inside this class.</para>
    /// <para>Expected outcome: The distance, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The second cell.</param>
    private static int? MeasureDistance(HexCell origin, HexCell destination) =>
        origin.Resolution != destination.Resolution
            ? null
            : HexLines.MeasureDistance(origin, destination) ?? Cache.Distance(origin, destination);
}
