using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>Works out how far each texel is from the edge of its own cell.</summary>
/// <remarks>
/// <para>Purpose: Borders drawn by comparing neighboring cell IDs look like stairs when the camera is close, so each texel stores a distance, as <c>min(distance in texels / 8, 1) * 255</c>. Texels more than 8 texels from the edge, and texels off the map, store 255.</para>
/// <para>When to use: By <see cref="SurfaceBuilder"/>, after <see cref="CellNumberGrid"/>.</para>
/// <para>Expected outcome: One byte for each texel. Only texels within 9 texels of a texel with another cell number are measured, against the cell's own corners, each edge cut into 8 great-circle pieces because a hex edge is curved on the map. At 60 degrees north the curve of a global hex is more than a texel deep.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BorderDistanceGrid
{
    /// <summary>The texels from a border at which the distance stops growing.</summary>
    /// <remarks>
    /// <para>Purpose: The stored byte reaches 255 at this distance.</para>
    /// <para>When to use: When scaling and when choosing which texels need measuring.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int FullDistance = 8;

    /// <summary>The pieces that each hex edge is cut into.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the curve of an edge on the map.</para>
    /// <para>When to use: When building a cell's segments.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int PiecesPerEdge = 8;

    /// <summary>Measures every texel that is near a border.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the texels within 9 texels of another cell number, with the left and right edges joined on a wrapping frame, and measures each against its own cell's segments, in parallel by row.</para>
    /// <para>When to use: Off the main thread, once for each surface.</para>
    /// <para>Expected outcome: One byte for each texel.</para>
    /// </remarks>
    /// <param name="request">The frame and the cells.</param>
    /// <param name="numbers">The cell number of each texel.</param>
    /// <param name="cancellation">Stops the work.</param>
    /// <exception cref="OperationCanceledException">The work was cancelled.</exception>
    public static byte[] Compute(SurfaceRequest request, ushort[] numbers, CancellationToken cancellation)
    {
        SurfaceFrame frame = request.Frame;
        byte[] result = new byte[numbers.Length];
        Array.Fill(result, (byte)255);
        bool[] near = NearBorder(frame, numbers, cancellation);
        var segments = new Segment[request.Cells.Length][];
        var options = new ParallelOptions { CancellationToken = cancellation };
        Parallel.For(0, frame.Rows, options, row =>
        {
            for (int column = 0; column < frame.Columns; column++)
            {
                int index = (row * frame.Columns) + column;
                int number = numbers[index];
                if (number == 0 || !near[index])
                {
                    continue;
                }

                Segment[] cellSegments = segments[number - 1] ?? BuildSegments(frame, request.Cells[number - 1]);
                segments[number - 1] ??= cellSegments;
                result[index] = Encode(DistanceTo(cellSegments, frame, (column + 0.5, row + 0.5)));
            }
        });
        return result;
    }

    /// <summary>Converts a distance in texels to the stored byte.</summary>
    /// <remarks>
    /// <para>Purpose: <c>min(distance / 8, 1) * 255</c>, rounded.</para>
    /// <para>When to use: By <see cref="Compute"/> and tests.</para>
    /// <para>Expected outcome: A byte from 0 to 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="texels">The distance in texels.</param>
    public static byte Encode(double texels) => (byte)Math.Round(Math.Min(texels / FullDistance, 1.0) * 255.0);

    /// <summary>Marks the texels within 9 texels of a texel with another cell number.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the distance work to a thin band. It marks texels with a different neighbor, then widens the mark by 9 texels each way, a square that holds the needed circle.</para>
    /// <para>When to use: By <see cref="Compute"/>.</para>
    /// <para>Expected outcome: A flag for each texel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="numbers">The cell number of each texel.</param>
    /// <param name="cancellation">Stops the work.</param>
    private static bool[] NearBorder(SurfaceFrame frame, ushort[] numbers, CancellationToken cancellation)
    {
        int columns = frame.Columns;
        int rows = frame.Rows;
        bool[] edge = new bool[numbers.Length];
        var options = new ParallelOptions { CancellationToken = cancellation };
        Parallel.For(0, rows, options, row =>
        {
            for (int column = 0; column < columns; column++)
            {
                int index = (row * columns) + column;
                int number = numbers[index];
                int east = frame.Wraps ? (column + 1) % columns : Math.Min(column + 1, columns - 1);
                int south = Math.Min(row + 1, rows - 1);
                if (number != numbers[(row * columns) + east] || number != numbers[(south * columns) + column])
                {
                    edge[index] = true;
                    edge[(row * columns) + east] = true;
                    edge[(south * columns) + column] = true;
                }
            }
        });
        bool[] horizontal = new bool[numbers.Length];
        const int Reach = FullDistance + 1;
        Parallel.For(0, rows, options, row =>
        {
            for (int column = 0; column < columns; column++)
            {
                bool any = false;
                for (int offset = -Reach; offset <= Reach && !any; offset++)
                {
                    int other = column + offset;
                    if (frame.Wraps)
                    {
                        other = ((other % columns) + columns) % columns;
                    }
                    else if (other < 0 || other >= columns)
                    {
                        continue;
                    }

                    any = edge[(row * columns) + other];
                }

                horizontal[(row * columns) + column] = any;
            }
        });
        bool[] near = new bool[numbers.Length];
        Parallel.For(0, rows, options, row =>
        {
            for (int column = 0; column < columns; column++)
            {
                bool any = false;
                for (int offset = -Reach; offset <= Reach && !any; offset++)
                {
                    int other = row + offset;
                    any = other >= 0 && other < rows && horizontal[(other * columns) + column];
                }

                near[(row * columns) + column] = any;
            }
        });
        return near;
    }

    /// <summary>Cuts the outline of a cell into pieces, in texel coordinates.</summary>
    /// <remarks>
    /// <para>Purpose: Projects each piece of each edge on the frame, with the cell aligned to the frame's middle and each corner to the one before it, so a cell that straddles 180 degrees is whole. Azimuthal frames need no alignment.</para>
    /// <para>When to use: Once for each cell that has near-border texels.</para>
    /// <para>Expected outcome: Six edges of 8 pieces each. A pentagon has five.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="cell">The cell.</param>
    private static Segment[] BuildSegments(SurfaceFrame frame, HexCell cell)
    {
        IMapProjection projection = frame.Projection;
        System.Collections.Immutable.ImmutableArray<LatLng> corners = HexGrid.Boundary(cell);
        double middleLongitude = projection.Unproject(new PlanePoint(frame.MiddleX, 0)).Longitude;
        double reference = projection.IsCylindrical ? WebMercator.AlignLongitude(HexGrid.Center(cell).Longitude, middleLongitude) : 0;
        var pieces = new List<Segment>();
        for (int i = 0; i < corners.Length; i++)
        {
            LatLng start = corners[i];
            LatLng end = corners[(i + 1) % corners.Length];
            LatLng previous = start with { Longitude = projection.IsCylindrical ? WebMercator.AlignLongitude(start.Longitude, reference) : start.Longitude };
            for (int step = 1; step <= PiecesPerEdge; step++)
            {
                LatLng next = GreatCircle(start, end, (double)step / PiecesPerEdge);
                if (projection.IsCylindrical)
                {
                    next = next with { Longitude = WebMercator.AlignLongitude(next.Longitude, previous.Longitude) };
                }

                PlanePoint a = projection.Project(previous);
                PlanePoint b = projection.Project(next);
                pieces.Add(new Segment((a.X - frame.West) / frame.TexelSize, (frame.North - a.Y) / frame.TexelSize, (b.X - frame.West) / frame.TexelSize, (frame.North - b.Y) / frame.TexelSize));
                previous = next;
            }
        }

        return [.. pieces];
    }

    /// <summary>Gives the point a fraction of the way along a great circle.</summary>
    /// <remarks>
    /// <para>Purpose: Spherical interpolation between two corners.</para>
    /// <para>When to use: When cutting an edge.</para>
    /// <para>Expected outcome: A point on the great circle through both corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The first corner.</param>
    /// <param name="end">The second corner.</param>
    /// <param name="fraction">The fraction from 0 to 1.</param>
    private static LatLng GreatCircle(LatLng start, LatLng end, double fraction)
    {
        (double ax, double ay, double az) = ToVector(start);
        (double bx, double by, double bz) = ToVector(end);
        double dot = Math.Clamp((ax * bx) + (ay * by) + (az * bz), -1.0, 1.0);
        double angle = Math.Acos(dot);
        if (angle < 1e-12)
        {
            return start;
        }

        double wa = Math.Sin((1.0 - fraction) * angle) / Math.Sin(angle);
        double wb = Math.Sin(fraction * angle) / Math.Sin(angle);
        double x = (wa * ax) + (wb * bx);
        double y = (wa * ay) + (wb * by);
        double z = (wa * az) + (wb * bz);
        return new LatLng(Math.Atan2(z, Math.Sqrt((x * x) + (y * y))) * 180.0 / Math.PI, Math.Atan2(y, x) * 180.0 / Math.PI);
    }

    /// <summary>Turns a latitude and longitude into a unit vector.</summary>
    /// <remarks>
    /// <para>Purpose: Input of <see cref="GreatCircle"/>.</para>
    /// <para>When to use: By <see cref="GreatCircle"/>.</para>
    /// <para>Expected outcome: A vector of length 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point in degrees.</param>
    private static (double X, double Y, double Z) ToVector(LatLng point)
    {
        double latitude = point.Latitude * Math.PI / 180.0;
        double longitude = point.Longitude * Math.PI / 180.0;
        return (Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude));
    }

    /// <summary>Gives the distance from a texel center to the nearest piece of its cell's outline.</summary>
    /// <remarks>
    /// <para>Purpose: On a wrapping frame, each piece is first moved by whole world widths to the copy nearest the texel, which gives the same answer as aligning longitudes without special cases at 180 degrees.</para>
    /// <para>When to use: For each near-border texel.</para>
    /// <para>Expected outcome: The distance in texels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="segments">The cell's pieces.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="point">The texel center, as column and row.</param>
    private static double DistanceTo(Segment[] segments, SurfaceFrame frame, (double Column, double Row) point)
    {
        double best = double.MaxValue;
        foreach (Segment piece in segments)
        {
            double shift = frame.Wraps ? Math.Round((point.Column - ((piece.X0 + piece.X1) / 2.0)) / frame.Columns) * frame.Columns : 0.0;
            double dx = piece.X1 - piece.X0;
            double dy = piece.Y1 - piece.Y0;
            double px = point.Column - (piece.X0 + shift);
            double py = point.Row - piece.Y0;
            double lengthSquared = (dx * dx) + (dy * dy);
            double along = lengthSquared < 1e-18 ? 0.0 : Math.Clamp(((px * dx) + (py * dy)) / lengthSquared, 0.0, 1.0);
            double ex = px - (along * dx);
            double ey = py - (along * dy);
            best = Math.Min(best, (ex * ex) + (ey * ey));
        }

        return Math.Sqrt(best);
    }

    /// <summary>One piece of a cell's outline, in texel coordinates.</summary>
    /// <remarks>
    /// <para>Purpose: A straight stretch between two points.</para>
    /// <para>When to use: By <see cref="DistanceTo"/>.</para>
    /// <para>Expected outcome: A value that compares by its four numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="X0">The first point's column.</param>
    /// <param name="Y0">The first point's row.</param>
    /// <param name="X1">The second point's column.</param>
    /// <param name="Y1">The second point's row.</param>
    private readonly record struct Segment(double X0, double Y0, double X1, double Y1);
}
