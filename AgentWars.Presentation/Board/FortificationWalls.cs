using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>The solid parts of the wall of a fortified hex or battle cell.</summary>
/// <remarks>
/// <para>Purpose: A wall grows in four levels: low corner bastions, then a low wall that joins them, then taller bastions, then a taller wall. It stands on a smaller copy of the hex's outline, built from the hex's real corners, and every drawing of it, the map's mesh and the flat pictures, comes from here.</para>
/// <para>When to use: For each hex or cell with a fortification level.</para>
/// <para>Expected outcome: Parts, outlines and height samples in the plane coordinates of the ring.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class FortificationWalls
{
    /// <summary>Gives the parts of the wall of one level.</summary>
    /// <remarks>
    /// <para>Purpose: The four levels of <see cref="WallDimensions"/>.</para>
    /// <para>When to use: Once for each fortified hex or cell.</para>
    /// <para>Expected outcome: One bastion for each corner, then the curtain from level 2 up. No parts at level 0 or for a ring without corners.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null ring.</para>
    /// </remarks>
    /// <param name="ring">The boundary points of the cell, not repeating the first.</param>
    /// <param name="cornerCount">The cell's corners (<see cref="CornerCount"/>).</param>
    /// <param name="level">The fortification level, from 0 to <see cref="FortificationOutline.MaxLevel"/>.</param>
    public static ImmutableArray<WallPart> Parts(IReadOnlyList<PlanePoint> ring, int cornerCount, int level)
    {
        ArgumentNullException.ThrowIfNull(ring);
        if (level <= 0)
        {
            return [];
        }

        ImmutableArray<ImmutableArray<PlanePoint>> edges = FortificationOutline.Edges(ring, cornerCount);
        if (edges.IsEmpty)
        {
            return [];
        }

        var middle = new PlanePoint(edges.Average(edge => edge[0].X), edges.Average(edge => edge[0].Y));
        PlanePoint[] corners = [.. edges.Select(edge => Toward(middle, edge[0], WallDimensions.WallLine))];
        bool tall = level >= 3;
        double arm = tall ? WallDimensions.TallArm : WallDimensions.LowArm;
        double width = tall ? WallDimensions.TallBastionWidth : WallDimensions.LowBastionWidth;
        double height = tall ? WallDimensions.TallBastionHeight : WallDimensions.LowBastionHeight;
        ImmutableArray<WallPart>.Builder parts = ImmutableArray.CreateBuilder<WallPart>();
        for (int index = 0; index < corners.Length; index++)
        {
            PlanePoint corner = corners[index];
            PlanePoint before = corners[(index + corners.Length - 1) % corners.Length];
            PlanePoint after = corners[(index + 1) % corners.Length];
            parts.Add(new WallPart([Toward(corner, before, arm), corner, Toward(corner, after, arm)], Closed: false, width, height));
        }

        if (level >= 2)
        {
            double curtain = level >= 4 ? WallDimensions.TallCurtainHeight : WallDimensions.LowCurtainHeight;
            parts.Add(new WallPart([.. corners], Closed: true, WallDimensions.CurtainWidth, curtain));
        }

        return parts.ToImmutable();
    }

    /// <summary>Gives the two sides of a part.</summary>
    /// <remarks>
    /// <para>Purpose: Offsets the line by half the width with mitered joins, so that corners are sharp. The ends of an open part are square.</para>
    /// <para>When to use: By the mesh and the flat drawings.</para>
    /// <para>Expected outcome: A point on each side for each point of the line.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null part.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    public static WallBand Band(WallPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        int count = part.Line.Length;
        ImmutableArray<PlanePoint>.Builder inner = ImmutableArray.CreateBuilder<PlanePoint>(count);
        ImmutableArray<PlanePoint>.Builder outer = ImmutableArray.CreateBuilder<PlanePoint>(count);
        for (int index = 0; index < count; index++)
        {
            PlanePoint point = part.Line[index];
            PlanePoint? into = part.Closed || index > 0 ? Left(part.Line[(index + count - 1) % count], point) : null;
            PlanePoint? away = part.Closed || index < count - 1 ? Left(point, part.Line[(index + 1) % count]) : null;
            PlanePoint first = into ?? away!.Value;
            PlanePoint second = away ?? first;

            // The miter of two unit normals: their sum over one plus their dot product reaches both offset lines.
            double share = part.Width / 2.0 / Math.Max(0.2, 1.0 + (first.X * second.X) + (first.Y * second.Y));
            double x = (first.X + second.X) * share;
            double y = (first.Y + second.Y) * share;
            inner.Add(new PlanePoint(point.X + x, point.Y + y));
            outer.Add(new PlanePoint(point.X - x, point.Y - y));
        }

        return new WallBand(inner.MoveToImmutable(), outer.MoveToImmutable());
    }

    /// <summary>Gives the places along a part where heights are read.</summary>
    /// <remarks>
    /// <para>Purpose: A wall follows the terrain along its length: every corner, and <see cref="WallDimensions.SamplesPerEdge"/> even steps along each straight run.</para>
    /// <para>When to use: By the mesh.</para>
    /// <para>Expected outcome: The samples in order along the line. A closed part's last sample is its first again.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null part.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    public static ImmutableArray<WallSample> Samples(WallPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        WallBand band = Band(part);
        int count = part.Line.Length;
        int runs = part.Closed ? count : count - 1;
        ImmutableArray<WallSample>.Builder samples = ImmutableArray.CreateBuilder<WallSample>((runs * WallDimensions.SamplesPerEdge) + 1);
        for (int step = 0; step <= runs * WallDimensions.SamplesPerEdge; step++)
        {
            int run = Math.Min(step / WallDimensions.SamplesPerEdge, runs - 1);
            double share = (double)(step - (run * WallDimensions.SamplesPerEdge)) / WallDimensions.SamplesPerEdge;
            int next = (run + 1) % count;
            samples.Add(new WallSample(
                Toward(part.Line[run], part.Line[next], share),
                Toward(band.Inner[run], band.Inner[next], share),
                Toward(band.Outer[run], band.Outer[next], share)));
        }

        return samples.MoveToImmutable();
    }

    /// <summary>Gives a level 4 wall of a regular hexagon as seen from above.</summary>
    /// <remarks>
    /// <para>Purpose: The flat drawings of a wall, in the legend and the documentation pictures, take the same shape as the map's.</para>
    /// <para>When to use: When a flat wall is drawn. The caller scales the points.</para>
    /// <para>Expected outcome: Each straight run of the curtain wall and of each bastion as four corners, round a hexagon with corners on the X axis and its middle at the origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radius">The hexagon's radius in world units.</param>
    public static ImmutableArray<ImmutableArray<PlanePoint>> TopView(double radius)
    {
        PlanePoint[] ring = [.. Enumerable.Range(0, 6).Select(side => new PlanePoint(radius * Math.Cos(side * Math.PI / 3.0), radius * Math.Sin(side * Math.PI / 3.0)))];
        ImmutableArray<ImmutableArray<PlanePoint>>.Builder pieces = ImmutableArray.CreateBuilder<ImmutableArray<PlanePoint>>();
        foreach (WallPart part in Parts(ring, 6, FortificationOutline.MaxLevel))
        {
            WallBand band = Band(part);
            int count = part.Line.Length;
            for (int index = 0; index < (part.Closed ? count : count - 1); index++)
            {
                int next = (index + 1) % count;
                pieces.Add([band.Inner[index], band.Inner[next], band.Outer[next], band.Outer[index]]);
            }
        }

        return pieces.ToImmutable();
    }

    /// <summary>Gives the number of corners of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A pentagon's projected ring can hold more than five points, so the ring's length does not say.</para>
    /// <para>When to use: Before <see cref="Parts"/>.</para>
    /// <para>Expected outcome: 5 for a pentagon and 6 otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public static int CornerCount(HexCell cell) => HexGrid.Pentagons(cell.Resolution).Contains(cell) ? 5 : 6;

    /// <summary>Gives the point a share of the way from one point to another.</summary>
    /// <param name="from">The start.</param>
    /// <param name="to">The end.</param>
    /// <param name="share">The share of the way.</param>
    private static PlanePoint Toward(PlanePoint from, PlanePoint to, double share) =>
        new(from.X + ((to.X - from.X) * share), from.Y + ((to.Y - from.Y) * share));

    /// <summary>Gives the unit normal on the left of a segment.</summary>
    /// <param name="from">The start.</param>
    /// <param name="to">The end.</param>
    private static PlanePoint Left(PlanePoint from, PlanePoint to)
    {
        double x = to.X - from.X;
        double y = to.Y - from.Y;
        double length = Math.Sqrt((x * x) + (y * y));
        return length > 0.0 ? new PlanePoint(-y / length, x / length) : default;
    }
}
