using System.Collections.Immutable;
using AgentWars.Core.Recordings;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Replay;

/// <summary>The vertices of the sight lines of one turn in one terrain column, for one pass.</summary>
/// <remarks>
/// <para>Purpose: Holds the arrays that the client turns into one mesh, so a turn with over a hundred lines needs a few nodes and not a hundred. Every vertex carries its seat's color and its opacity along the line in <see cref="Colors"/>, and its share of the line's length in the first number of its <see cref="Uvs"/>.</para>
/// <para>When to use: Made by <see cref="SightMesh"/> on a worker and read by the client on the main thread.</para>
/// <para>Expected outcome: Triangles of flat ribbons that follow the terrain, in the column's own coordinates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The terrain column that the part lies in.</param>
/// <param name="IsCasing">Whether this is the white casing under the colored lines.</param>
/// <param name="Positions">Three numbers for each vertex: x, y and z.</param>
/// <param name="Uvs">Two numbers for each vertex: the share along the line, then the side of the ribbon (0 or 1).</param>
/// <param name="Colors">Four numbers for each vertex: red, green and blue from 0 to 1, then the opacity.</param>
/// <param name="Indices">The triangles.</param>
public sealed record SightPart(int Column, bool IsCasing, ImmutableArray<float> Positions, ImmutableArray<float> Uvs, ImmutableArray<float> Colors, ImmutableArray<int> Indices);

/// <summary>Where a ring grows, and in which color.</summary>
/// <remarks>
/// <para>Purpose: A new contact gets one ring at the spotted hex, for each seat and hex.</para>
/// <para>When to use: Made by <see cref="SightMesh"/>.</para>
/// <para>Expected outcome: A place in the coordinates of its terrain column.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The terrain column.</param>
/// <param name="X">The x in the column's coordinates.</param>
/// <param name="Y">The height just above the ground.</param>
/// <param name="Z">The z.</param>
/// <param name="Color">The seat's color.</param>
public readonly record struct SightRingPlace(int Column, double X, double Y, double Z, RgbColor Color);

/// <summary>Everything that the client draws for the sight lines of a turn.</summary>
/// <remarks>
/// <para>Purpose: The result of <see cref="SightMesh.Build"/>.</para>
/// <para>When to use: Computed on a worker and handed to the main thread.</para>
/// <para>Expected outcome: Parts for the casing pass and the color pass, and the places of the rings.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Parts">The ribbon parts.</param>
/// <param name="Rings">The ring places.</param>
public sealed record SightGeometry(ImmutableArray<SightPart> Parts, ImmutableArray<SightRingPlace> Rings)
{
    /// <summary>Geometry with nothing in it.</summary>
    public static SightGeometry Empty { get; } = new([], []);
}

/// <summary>Turns the sight lines of a turn into ribbons that follow the ground.</summary>
/// <remarks>
/// <para>Purpose: The reference draws each line between the two hexes, one coin radius away from each center (<c>insetBeamSegment</c>). The port lays the route over the relief with <see cref="RouteLine"/> and merges all lines of a column into one part for each pass, which keeps a turn of over 100 lines to a few meshes. The work is pure arithmetic, so it runs on the worker that reads the frame.</para>
/// <para>When to use: When a turn that has sight lines is about to play, and again when the relief changes.</para>
/// <para>Expected outcome: A <see cref="SightGeometry"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SightMesh
{
    /// <summary>The lift of a ring over the ground, in world units.</summary>
    private const double RingLift = 0.45;

    /// <summary>Builds the geometry.</summary>
    /// <remarks>
    /// <para>Purpose: Each line starts and ends one coin radius from its hex centers. A line that is shorter than two such insets is cut by a quarter of its length at each end, and one without length is left out. The ribbon is as wide as an order line's times the line's width scale, with the white casing beneath. The opacity falls along the line from its start value to its end value.</para>
    /// <para>When to use: On a worker.</para>
    /// <para>Expected outcome: Parts in drawing order, the ongoing lines before the new contacts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The turn's lines.</param>
    /// <param name="ground">The ground to follow.</param>
    /// <param name="coreHalfWidth">The half width of an order line's color, in world units.</param>
    /// <param name="casingHalfWidth">The half width of an order line's casing.</param>
    /// <param name="coinRadius">The coin radius, which the ends are inset by.</param>
    public static SightGeometry Build(SightLines lines, DrawnGround ground, double coreHalfWidth, double casingHalfWidth, double coinRadius)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(ground);
        List<Builder> builders = [];
        foreach (SightBeam beam in lines.Lines)
        {
            SightLineStyle style = SightLines.StyleOf(beam);
            RgbColor color = SightLines.ColorOf(beam);
            List<Piece> pieces = Trim(RouteLine.Build(ground, [beam.From, beam.To]), coinRadius);
            foreach (Piece piece in pieces)
            {
                BuilderFor(builders, piece.Column, isCasing: true).Add(piece, casingHalfWidth * style.WidthScale, (1.0, 1.0, 1.0), style, SightLines.CasingAlpha);
                BuilderFor(builders, piece.Column, isCasing: false).Add(piece, coreHalfWidth * style.WidthScale, (color.R / 255.0, color.G / 255.0, color.B / 255.0), style, 1.0);
            }
        }

        SurfaceFrame frame = ground.Surface.Frame;
        ImmutableArray<SightRingPlace>.Builder rings = ImmutableArray.CreateBuilder<SightRingPlace>();
        foreach (SightBeam ring in lines.Rings)
        {
            WorldPoint at = frame.WorldAt(AgentWars.Core.Geometry.HexGrid.Center(ring.To));
            rings.Add(new SightRingPlace(TerrainColumns.IndexOf(frame, at.X), at.X - (TerrainColumns.WidthsFromHome(frame, at.X) * frame.WorldWidth), ground.HeightAt(at.X, at.Z) + RingLift, at.Z, SightLines.ColorOf(ring)));
        }

        ImmutableArray<SightPart> parts = [.. builders.Where(builder => builder.IsCasing).Select(builder => builder.ToPart()), .. builders.Where(builder => !builder.IsCasing).Select(builder => builder.ToPart())];
        return new SightGeometry(parts, rings.ToImmutable());
    }

    /// <summary>Finds or starts the builder of a column and pass.</summary>
    /// <remarks>
    /// <para>Purpose: Lines of one column and pass share a builder.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The builder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builders">The builders so far.</param>
    /// <param name="column">The column.</param>
    /// <param name="isCasing">Whether it is the casing pass.</param>
    private static Builder BuilderFor(List<Builder> builders, int column, bool isCasing)
    {
        Builder? found = builders.Find(builder => builder.Column == column && builder.IsCasing == isCasing);
        if (found is null)
        {
            found = new Builder(column, isCasing);
            builders.Add(found);
        }

        return found;
    }

    /// <summary>Cuts the inset off both ends of a route and numbers the share along it.</summary>
    /// <remarks>
    /// <para>Purpose: A route may run through several columns. The inset and the share count along the whole route.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: One piece for each column that the trimmed route touches, or none when the route has no length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The route's parts.</param>
    /// <param name="coinRadius">The inset.</param>
    private static List<Piece> Trim(ImmutableArray<RoutePart> parts, double coinRadius)
    {
        double total = parts.Sum(part => LengthOf(part.Points));
        if (total < 1e-6)
        {
            return [];
        }

        double inset = total < 2.0 * coinRadius ? total / 4.0 : coinRadius;
        double from = inset;
        double to = total - inset;
        List<Piece> pieces = [];
        double walked = 0.0;
        foreach (RoutePart part in parts)
        {
            List<(double X, double Y, double Z, double Share)> kept = [];
            for (int index = 0; index < part.Points.Length; index++)
            {
                (double x, double y, double z) = part.Points[index];
                if (index == 0)
                {
                    Keep(kept, x, y, z, walked, from, to);
                    continue;
                }

                (double px, double py, double pz) = part.Points[index - 1];
                double length = Math.Sqrt(Math.Pow(x - px, 2) + Math.Pow(z - pz, 2));
                foreach (double edge in new[] { from, to })
                {
                    if (walked < edge && edge < walked + length && length > 1e-12)
                    {
                        double fraction = (edge - walked) / length;
                        Keep(kept, px + (fraction * (x - px)), py + (fraction * (y - py)), pz + (fraction * (z - pz)), edge, from, to);
                    }
                }

                walked += length;
                Keep(kept, x, y, z, walked, from, to);
            }

            if (kept.Count >= 2)
            {
                pieces.Add(new Piece(part.Column, [.. kept.OrderBy(point => point.Share).Select(point => (point.X, point.Y, point.Z, (point.Share - from) / (to - from)))]));
            }
        }

        return pieces;
    }

    /// <summary>Keeps a point when it lies between the two cuts.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the points of the trimmed route.</para>
    /// <para>When to use: By <see cref="Trim"/>.</para>
    /// <para>Expected outcome: The point is added with its distance along the route when it is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kept">The kept points.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="z">The z.</param>
    /// <param name="along">The distance along the route.</param>
    /// <param name="from">The first cut.</param>
    /// <param name="to">The last cut.</param>
    private static void Keep(List<(double X, double Y, double Z, double Share)> kept, double x, double y, double z, double along, double from, double to)
    {
        if (along >= from - 1e-9 && along <= to + 1e-9)
        {
            kept.Add((x, y, z, along));
        }
    }

    /// <summary>Gives the length of a polyline on the ground plane.</summary>
    /// <remarks>
    /// <para>Purpose: The reference measures a line on the map.</para>
    /// <para>When to use: By <see cref="Trim"/>.</para>
    /// <para>Expected outcome: The length in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points.</param>
    private static double LengthOf(ImmutableArray<(double X, double Y, double Z)> points)
    {
        double length = 0.0;
        for (int index = 1; index < points.Length; index++)
        {
            length += Math.Sqrt(Math.Pow(points[index].X - points[index - 1].X, 2) + Math.Pow(points[index].Z - points[index - 1].Z, 2));
        }

        return length;
    }

    /// <summary>A trimmed run of a line inside one column.</summary>
    /// <remarks>
    /// <para>Purpose: The points of one column with their share along the whole line.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: At least two points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Column">The column.</param>
    /// <param name="Points">The points with their share from 0 to 1.</param>
    private sealed record Piece(int Column, ImmutableArray<(double X, double Y, double Z, double Share)> Points);

    /// <summary>Collects the ribbons of one column and pass.</summary>
    /// <remarks>
    /// <para>Purpose: Appends vertices and triangles for each piece.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The arrays of one <see cref="SightPart"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Builder(int column, bool isCasing)
    {
        /// <summary>The vertex positions.</summary>
        private readonly List<float> _positions = [];

        /// <summary>The texture coordinates.</summary>
        private readonly List<float> _uvs = [];

        /// <summary>The colors.</summary>
        private readonly List<float> _colors = [];

        /// <summary>The triangles.</summary>
        private readonly List<int> _indices = [];

        /// <summary>The column.</summary>
        public int Column { get; } = column;

        /// <summary>Whether this is the casing pass.</summary>
        public bool IsCasing { get; } = isCasing;

        /// <summary>Adds a ribbon along a piece.</summary>
        /// <remarks>
        /// <para>Purpose: Two vertices for each point, on both sides of the line, and two triangles for each segment.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: The ribbon is appended.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="piece">The piece.</param>
        /// <param name="halfWidth">The half width.</param>
        /// <param name="color">The color of the pass, from 0 to 1.</param>
        /// <param name="style">The style of the line.</param>
        /// <param name="alphaScale">A factor on the opacity, which the casing uses.</param>
        public void Add(Piece piece, double halfWidth, (double R, double G, double B) color, SightLineStyle style, double alphaScale)
        {
            int first = _positions.Count / 3;
            for (int index = 0; index < piece.Points.Length; index++)
            {
                (double x, double y, double z, double share) = piece.Points[index];
                int before = Math.Max(index - 1, 0);
                int after = Math.Min(index + 1, piece.Points.Length - 1);
                double dx = piece.Points[after].X - piece.Points[before].X;
                double dz = piece.Points[after].Z - piece.Points[before].Z;
                double length = Math.Sqrt((dx * dx) + (dz * dz));
                (dx, dz) = length < 1e-9 ? (1.0, 0.0) : (dx / length, dz / length);
                double opacity = (style.StartOpacity + ((style.EndOpacity - style.StartOpacity) * share)) * alphaScale;
                if (!IsCasing)
                {
                    opacity = SightLines.LitCoreOpacity(opacity);
                }

                for (int side = 0; side < 2; side++)
                {
                    double sign = side == 0 ? -1.0 : 1.0;
                    _positions.AddRange([(float)(x + (sign * dz * halfWidth)), (float)y, (float)(z - (sign * dx * halfWidth))]);
                    _uvs.AddRange([(float)share, side]);
                    _colors.AddRange([(float)color.R, (float)color.G, (float)color.B, (float)opacity]);
                }
            }

            for (int index = 0; index < piece.Points.Length - 1; index++)
            {
                int a = first + (index * 2);
                _indices.AddRange([a, a + 1, a + 2, a + 1, a + 3, a + 2]);
            }
        }

        /// <summary>Freezes the arrays.</summary>
        /// <remarks>
        /// <para>Purpose: The part is immutable.</para>
        /// <para>When to use: At the end of <see cref="Build"/>.</para>
        /// <para>Expected outcome: A part.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public SightPart ToPart() => new(Column, IsCasing, [.. _positions], [.. _uvs], [.. _colors], [.. _indices]);
    }
}
