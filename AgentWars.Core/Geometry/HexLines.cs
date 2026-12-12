using System.Collections.Immutable;
using AgentWars.Core.Logging;
using H3;
using H3.Algorithms;
using H3.Extensions;
using H3.Model;

namespace AgentWars.Core.Geometry;

/// <summary>Distance, straight paths and local coordinates between two cells at one resolution.</summary>
/// <remarks>
/// <para>Purpose: Answers the same as the reference's <c>gridDistance</c>, <c>gridPathCells</c> and <c>cellToLocalIj</c>, including the cases where h3-js throws, which return null here. The library returns -1 or an empty path there, and rebuilds a straight path with different rounding, so these functions fix both.</para>
/// <para>When to use: For cells that are close enough for H3 to measure. <see cref="HexRange"/> adds a search for pairs that are not.</para>
/// <para>Expected outcome: Null means that h3-js would have thrown.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexLines
{
    /// <summary>Counts the steps between two cells when H3 can measure them.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>gridDistance</c>, and of the reference's <c>computeGridDistancePure</c>, which the reference uses on purpose where it wants no search.</para>
    /// <para>When to use: When a quick answer is enough, and an unmeasurable pair can be treated as unknown.</para>
    /// <para>Expected outcome: The distance, or null where h3-js throws, such as for cells too far apart on the icosahedron or of different resolutions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The second cell.</param>
    public static int? Distance(HexCell origin, HexCell destination)
    {
        GameLog.Trace("Distance from {0} to {1}", origin, destination);
        return MeasureDistance(origin, destination);
    }

    /// <summary>Finds the local coordinates of a cell around an origin.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>cellToLocalIj</c>. It fails on exactly the pairs where <see cref="Distance"/> is null, so this checks the distance first to avoid the library's exceptions.</para>
    /// <para>When to use: When placing cells on a flat grid around an origin.</para>
    /// <para>Expected outcome: The coordinates, or null where h3-js throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The cell that defines the grid.</param>
    /// <param name="cell">The cell to place.</param>
    public static LocalIj? ToLocalIj(HexCell origin, HexCell cell)
    {
        GameLog.Trace("Local coordinates of {0} around {1}", cell, origin);
        if (MeasureDistance(origin, cell) is null)
        {
            return null;
        }

        CoordIJ local = origin.Index.CellToLocalIj(cell.Index);
        return new LocalIj(local.I, local.J);
    }

    /// <summary>Draws the straight line of cells between two cells.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>gridPathCells</c>. It copies an h3-js bug on purpose: when a line starts at a pentagon and crosses its missing wedge, h3-js ignores the error and returns the cells so far plus one half-built cell in base cell 0, so the path may end early in a cell that is not on the line. The reference game uses that result, and its behavior must not change before the parity gate.</para>
    /// <para>When to use: For cells that H3 can measure. Use <see cref="HexRange.Path"/> for any pair.</para>
    /// <para>Expected outcome: The origin first and the destination last, or null where h3-js throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The second cell.</param>
    public static ImmutableArray<HexCell>? StraightPath(HexCell origin, HexCell destination)
    {
        GameLog.Trace("Straight path from {0} to {1}", origin, destination);
        if (MeasureDistance(origin, destination) is not int distance)
        {
            return null;
        }

        CoordIJK start = origin.Index.CellToLocalIjk(origin.Index).Cube();
        CoordIJK end = origin.Index.CellToLocalIjk(destination.Index).Cube();
        double inverse = distance > 0 ? 1.0 / distance : 0;
        double stepI = (end.I - start.I) * inverse;
        double stepJ = (end.J - start.J) * inverse;
        double stepK = (end.K - start.K) * inverse;
        var path = ImmutableArray.CreateBuilder<HexCell>(distance + 1);
        for (int step = 0; step <= distance; step++)
        {
            CoordIJK local = RoundToCell(start.I + (stepI * step), start.J + (stepJ * step), start.K + (stepK * step)).Uncube();
            H3Index cell = origin.Index.LocalIjkToCell(local);
            if (cell == H3Index.Invalid)
            {
                path.Add(new HexCell(UnfinishedCell(origin.Resolution, local)));
                break;
            }

            path.Add(new HexCell(cell));
        }

        return path.ToImmutable();
    }

    /// <summary>Measures a distance without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the other functions here and the range functions in <see cref="HexRange"/> measure without one log line each.</para>
    /// <para>When to use: Only from other geometry code.</para>
    /// <para>Expected outcome: The distance, or null where h3-js throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The second cell.</param>
    internal static int? MeasureDistance(HexCell origin, HexCell destination)
    {
        int distance = Lines.GridDistance(origin.Index, destination.Index);
        return distance < 0 ? null : distance;
    }

    /// <summary>Rounds fractional cube coordinates to the nearest cell.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the C library's cube rounding, which rounds halves away from zero and fixes the coordinate with the largest error. The pocketken.H3 version rounds differently.</para>
    /// <para>When to use: For each step of a straight path.</para>
    /// <para>Expected outcome: Cube coordinates that sum to zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="i">The fractional I coordinate.</param>
    /// <param name="j">The fractional J coordinate.</param>
    /// <param name="k">The fractional K coordinate.</param>
    private static CoordIJK RoundToCell(double i, double j, double k)
    {
        int roundedI = RoundAwayFromZero(i);
        int roundedJ = RoundAwayFromZero(j);
        int roundedK = RoundAwayFromZero(k);
        double errorI = Math.Abs(roundedI - i);
        double errorJ = Math.Abs(roundedJ - j);
        double errorK = Math.Abs(roundedK - k);
        if (errorI > errorJ && errorI > errorK)
        {
            roundedI = -roundedJ - roundedK;
        }
        else if (errorJ > errorK)
        {
            roundedJ = -roundedI - roundedK;
        }
        else
        {
            roundedK = -roundedI - roundedJ;
        }

        return new CoordIJK(roundedI, roundedJ, roundedK);
    }

    /// <summary>Rounds half away from zero, as the C library's <c>round</c> does.</summary>
    /// <remarks>
    /// <para>Purpose: C# rounds halves to even by default, which gives different cells on a tie.</para>
    /// <para>When to use: In <see cref="RoundToCell"/>.</para>
    /// <para>Expected outcome: The nearest whole number, with halves moving away from zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number to round.</param>
    private static int RoundAwayFromZero(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

    /// <summary>Builds the half-finished cell that h3-js returns when a line leaves the grid.</summary>
    /// <remarks>
    /// <para>Purpose: h3-js ignores the C library's error code, so it returns the index as far as the library had built it: base cell 0, with the digits of the local coordinates. Copying it keeps the reference's results.</para>
    /// <para>When to use: In <see cref="StraightPath"/>, when the library cannot place a step.</para>
    /// <para>Expected outcome: An index in base cell 0 that is a valid cell and not a pentagon, but is not a cell on the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="resolution">The resolution of the origin.</param>
    /// <param name="local">The local coordinates that the library could not place.</param>
    private static H3Index UnfinishedCell(int resolution, CoordIJK local)
    {
        H3Index cell = H3Index.Create(resolution, 0, Direction.Invalid);
        for (int level = resolution; level > 0; level--)
        {
            CoordIJK finer = local;
            bool isOdd = level % 2 == 1;
            local = isOdd ? CoordIJK.UpAperture7CounterClockwise(local) : CoordIJK.UpApertureClockwise(local);
            CoordIJK center = isOdd ? CoordIJK.DownAperture7CounterClockwise(local) : CoordIJK.DownApertureClockwise(local);
            Direction digit = CoordIJK.Normalize(finer - center);
            cell.SetDirectionForResolution(level, digit);
        }

        return cell;
    }
}
