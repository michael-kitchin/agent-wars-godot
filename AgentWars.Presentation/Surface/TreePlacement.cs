using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>Where the trees of a forest hex stand.</summary>
/// <remarks>
/// <para>Purpose: About 40 trees in each forest hex, at positions from a small hash of the cell's text and the tree's number, so a hex looks the same every time. It uses neither <c>Random.Shared</c> nor <c>string.GetHashCode</c>, which changes between runs. Points in water, in another cell, or under the hex's coin are left out.</para>
/// <para>When to use: When the map loads, for each forest hex.</para>
/// <para>Expected outcome: Equal results on two calls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TreePlacement
{
    /// <summary>The candidates for each hex.</summary>
    /// <remarks>
    /// <para>Purpose: The count before points are left out.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 40.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PerHex = 40;

    /// <summary>The water share from which a texel counts as water.</summary>
    /// <remarks>
    /// <para>Purpose: Trees do not stand in water.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 128, half of 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int WaterLimit = 128;

    /// <summary>Places the trees of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules in the class comment.</para>
    /// <para>When to use: For each forest hex.</para>
    /// <para>Expected outcome: Up to 40 world positions in column-home coordinates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for cell numbers and water.</param>
    /// <param name="cell">The forest hex.</param>
    /// <param name="coin">The world position of the hex's coin, or null.</param>
    public static ImmutableArray<WorldPoint> Place(MapSurface surface, HexCell cell, WorldPoint? coin)
    {
        SurfaceFrame frame = surface.Frame;
        LatLng center = HexGrid.Center(cell);
        ImmutableArray<LatLng> boundary = HexGrid.Boundary(cell);
        double spanLat = boundary.Max(corner => Math.Abs(corner.Latitude - center.Latitude));
        double spanLon = boundary.Max(corner => Math.Abs(Difference(corner.Longitude, center.Longitude)));
        string text = cell.ToString();
        ImmutableArray<WorldPoint>.Builder trees = ImmutableArray.CreateBuilder<WorldPoint>();
        for (int index = 0; index < PerHex; index++)
        {
            var point = new LatLng(center.Latitude + (((2.0 * Unit(text, index, 0)) - 1.0) * spanLat), center.Longitude + (((2.0 * Unit(text, index, 1)) - 1.0) * spanLon));
            if (Math.Abs(point.Latitude) >= frame.Projection.MaxAbsLatitude - 0.01)
            {
                continue;
            }

            TexelPoint texel = frame.TexelAt(point);
            int row = (int)Math.Floor(texel.Row);
            int column = (int)Math.Floor(texel.Column);
            column = frame.Wraps ? ((column % frame.Columns) + frame.Columns) % frame.Columns : column;
            if (row < 0 || row >= frame.Rows || column < 0 || column >= frame.Columns || surface.CellAt(column, row) != cell || surface.WaterAt(column, row) >= WaterLimit)
            {
                continue;
            }

            WorldPoint world = frame.WorldAt(point);
            if (coin is WorldPoint under && Math.Sqrt(Math.Pow(world.X - under.X, 2) + Math.Pow(world.Z - under.Z, 2)) < TokenPlacement.Radius + 0.3)
            {
                continue;
            }

            trees.Add(world);
        }

        return trees.ToImmutable();
    }

    /// <summary>Gives a number from 0 up to 1 from the cell's text, the tree's number and an axis.</summary>
    /// <remarks>
    /// <para>Purpose: FNV-1a over the UTF-8 bytes followed by a finishing mix (the last bytes of FNV-1a alone leave the high bits correlated, which drew trees in lines), so that the answer is the same on every run and machine.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A value in [0, 1).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The cell's text.</param>
    /// <param name="index">The tree's number.</param>
    /// <param name="axis">0 for latitude, 1 for longitude.</param>
    private static double Unit(string text, int index, int axis)
    {
        ulong hash = 14695981039346656037UL;
        foreach (byte value in Encoding.UTF8.GetBytes($"{text}:{index}:{axis}"))
        {
            hash = (hash ^ value) * 1099511628211UL;
        }

        hash ^= hash >> 33;
        hash *= 0xff51afd7ed558ccdUL;
        hash ^= hash >> 33;
        hash *= 0xc4ceb9fe1a85ec53UL;
        hash ^= hash >> 33;
        return (hash >> 11) / (double)(1UL << 53);
    }

    /// <summary>Gives the short difference between two longitudes.</summary>
    /// <remarks>
    /// <para>Purpose: A corner across 180 degrees is near its center.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A value from -180 to 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first longitude.</param>
    /// <param name="b">The second longitude.</param>
    private static double Difference(double a, double b) => (a - b) - (360.0 * Math.Round((a - b) / 360.0));
}
