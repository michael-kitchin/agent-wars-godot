using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>Where the hints of a hex stand.</summary>
/// <remarks>
/// <para>Purpose: The trees, dunes, rocks, grass tufts, ice floes and reeds of a hex, at positions from a small hash of the cell's text, the hint's kind and its number, so a hex looks the same every time. The trees use the hash text of the first version, "{cell}:{index}:{axis}", so they stay where they were. It uses neither <c>Random.Shared</c> nor <c>string.GetHashCode</c>, which changes between runs. Points in water, in another cell, near the poles, or under the hex's coin are left out. Axes 0 and 1 give the point, 2 the turn, 3 the size and 4 the shade. All the dunes of a hex face one wind direction, within 15 degrees.</para>
/// <para>When to use: When the map loads, for each hex that has hints.</para>
/// <para>Expected outcome: Equal results on two calls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HintPlacement
{
    /// <summary>How far from a hex's piece a hint must stay: the circle that kept hints out from under the coins, kept so that no tree moves.</summary>
    public const double FreeRadius = 1.9;

    /// <summary>The spread of a hex's dunes around its wind direction, in radians.</summary>
    private const double WindSpread = 15.0 * Math.PI / 180.0;

    /// <summary>The water share from which a texel counts as water.</summary>
    /// <remarks>
    /// <para>Purpose: Hints do not stand in water.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 128, half of 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int WaterLimit = 128;

    /// <summary>Places the hints of one kind in one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules in the class comment.</para>
    /// <para>When to use: For each hex and each of its kinds.</para>
    /// <para>Expected outcome: Up to the kind's count at the hex's level (<see cref="HintKinds.PerHex"/> times <see cref="HintStep.CountShare"/>) spots in column-home coordinates. A lower level's spots are the first spots of a higher one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for cell numbers and water.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="coin">The world position of the hex's coin, or null.</param>
    /// <param name="kind">The hint.</param>
    /// <param name="level">The hex's level (<see cref="TerrainLevels"/>), which sets how many to try to place and how large.</param>
    public static ImmutableArray<HintSpot> Place(MapSurface surface, HexCell cell, WorldPoint? coin, HintKind kind, HintLevel level)
    {
        SurfaceFrame frame = surface.Frame;
        LatLng center = HexGrid.Center(cell);
        ImmutableArray<LatLng> boundary = HexGrid.Boundary(cell);
        double spanLat = boundary.Max(corner => Math.Abs(corner.Latitude - center.Latitude));
        double spanLon = boundary.Max(corner => Math.Abs(Difference(corner.Longitude, center.Longitude)));
        string text = kind == HintKind.Tree ? cell.ToString() : $"{cell}:{kind}";
        double wind = Unit($"{cell}:wind", 0, 0) * Math.PI;
        (double low, double high) = HintKinds.SizeOf(kind);
        HintStep step = HintKinds.StepOf(kind, level);
        int count = (int)Math.Round(HintKinds.PerHex(kind) * step.CountShare);
        ImmutableArray<HintSpot>.Builder spots = ImmutableArray.CreateBuilder<HintSpot>();
        for (int index = 0; index < count; index++)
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
            if (coin is WorldPoint under && Math.Sqrt(Math.Pow(world.X - under.X, 2) + Math.Pow(world.Z - under.Z, 2)) < FreeRadius)
            {
                continue;
            }

            double yaw = kind == HintKind.Dune ? wind + (((2.0 * Unit(text, index, 2)) - 1.0) * WindSpread) : Unit(text, index, 2) * 2.0 * Math.PI;
            spots.Add(new HintSpot(world, yaw, low + (Unit(text, index, 3) * (high - low)), ((2.0 * Unit(text, index, 4)) - 1.0) * 0.08) { Height = step.HeightShare, Width = step.WidthShare });
        }

        return spots.ToImmutable();
    }

    /// <summary>Places the block of one urban tactical cell.</summary>
    /// <remarks>
    /// <para>Purpose: A block stands at the middle of its tactical cell, with the turn, height and shade from the cell's hash.</para>
    /// <para>When to use: When the urban spots of a match map are prepared.</para>
    /// <para>Expected outcome: One spot, or null when the cell's middle is off the map or in water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="tacticalCell">The tactical cell.</param>
    public static HintSpot? ForCell(MapSurface surface, HexCell tacticalCell)
    {
        SurfaceFrame frame = surface.Frame;
        LatLng center = HexGrid.Center(tacticalCell);
        if (Math.Abs(center.Latitude) >= frame.Projection.MaxAbsLatitude - 0.01)
        {
            return null;
        }

        TexelPoint texel = frame.TexelAt(center);
        int row = (int)Math.Floor(texel.Row);
        int column = (int)Math.Floor(texel.Column);
        column = frame.Wraps ? ((column % frame.Columns) + frame.Columns) % frame.Columns : column;
        if (row < 0 || row >= frame.Rows || column < 0 || column >= frame.Columns || surface.WaterAt(column, row) >= WaterLimit)
        {
            return null;
        }

        string text = $"{tacticalCell}:{HintKind.Block}";
        (double low, double high) = HintKinds.SizeOf(HintKind.Block);
        return new HintSpot(frame.WorldAt(center), Unit(text, 0, 2) * 2.0 * Math.PI, low + (Unit(text, 0, 3) * (high - low)), ((2.0 * Unit(text, 0, 4)) - 1.0) * 0.08);
    }

    /// <summary>Gives a number from 0 up to 1 from the cell's text, the hint's number and an axis.</summary>
    /// <remarks>
    /// <para>Purpose: FNV-1a over the UTF-8 bytes followed by a finishing mix (the last bytes of FNV-1a alone leave the high bits correlated, which drew trees in lines), so that the answer is the same on every run and machine.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A value in [0, 1).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The cell's text.</param>
    /// <param name="index">The hint's number.</param>
    /// <param name="axis">0 for latitude, 1 for longitude, 2 for the turn, 3 for the size and 4 for the shade.</param>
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
