using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The triangles of one wall part standing on the ground.</summary>
/// <remarks>
/// <para>Purpose: Caps and sides are painted differently, so they are kept apart.</para>
/// <para>When to use: Made by <see cref="WallMesh.Of"/>.</para>
/// <para>Expected outcome: Three corners for each triangle, wound clockwise seen from outside, as the engine's front faces are.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Caps">The top faces.</param>
/// <param name="Sides">The faces that look sideways: both sides, and the two ends of an open part.</param>
public readonly record struct WallSolid(ImmutableArray<HintPoint> Caps, ImmutableArray<HintPoint> Sides);

/// <summary>Stands a wall part on the ground.</summary>
/// <remarks>
/// <para>Purpose: The cap is level across the wall's width at the height of the terrain under its line plus the part's height, and follows the terrain along it. The wall starts a little below the lower of the terrain at its two sides, so no gap shows on a slope.</para>
/// <para>When to use: For each part of each wall, and again when the relief changes.</para>
/// <para>Expected outcome: A closed solid along the part's samples.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class WallMesh
{
    /// <summary>Gives the triangles of a part.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: By the client's wall layer, which only uploads them.</para>
    /// <para>Expected outcome: The caps and the sides. The points are in world units, with Y up and the plane's Y as Z.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    /// <param name="heightAt">The height of the ground at a world X and Z.</param>
    public static WallSolid Of(WallPart part, Func<double, double, double> heightAt)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(heightAt);
        Section[] sections =
        [
            .. FortificationWalls.Samples(part).Select(sample =>
            {
                double top = heightAt(sample.Center.X, sample.Center.Y) + part.Height;
                double bottom = Math.Min(heightAt(sample.Inner.X, sample.Inner.Y), heightAt(sample.Outer.X, sample.Outer.Y)) - WallDimensions.Sink;
                return new Section(
                    new HintPoint(sample.Inner.X, top, sample.Inner.Y),
                    new HintPoint(sample.Outer.X, top, sample.Outer.Y),
                    new HintPoint(sample.Inner.X, bottom, sample.Inner.Y),
                    new HintPoint(sample.Outer.X, bottom, sample.Outer.Y));
            }),
        ];
        List<HintPoint> caps = [];
        List<HintPoint> sides = [];
        for (int index = 1; index < sections.Length; index++)
        {
            (Section from, Section to) = (sections[index - 1], sections[index]);
            HintPoint inward = from.InnerTop - from.OuterTop;
            Face(caps, (from.InnerTop, to.InnerTop, to.OuterTop, from.OuterTop), new HintPoint(0.0, 1.0, 0.0));
            Face(sides, (from.InnerBottom, to.InnerBottom, to.InnerTop, from.InnerTop), inward);
            Face(sides, (from.OuterBottom, to.OuterBottom, to.OuterTop, from.OuterTop), inward * -1.0);
        }

        if (!part.Closed)
        {
            End(sides, sections[0], sections[0].InnerTop - sections[1].InnerTop);
            End(sides, sections[^1], sections[^1].InnerTop - sections[^2].InnerTop);
        }

        return new WallSolid([.. caps], [.. sides]);
    }

    /// <summary>Closes an end of an open part.</summary>
    /// <param name="sides">The side triangles.</param>
    /// <param name="section">The section at the end.</param>
    /// <param name="outward">The way that the end faces.</param>
    private static void End(List<HintPoint> sides, Section section, HintPoint outward) =>
        Face(sides, (section.InnerBottom, section.OuterBottom, section.OuterTop, section.InnerTop), outward with { Y = 0.0 });

    /// <summary>Adds a four-cornered face as two triangles that look a given way.</summary>
    /// <param name="triangles">The triangles.</param>
    /// <param name="corners">The corners in order round the face.</param>
    /// <param name="outward">A direction on the side that the face is seen from.</param>
    private static void Face(List<HintPoint> triangles, (HintPoint A, HintPoint B, HintPoint C, HintPoint D) corners, HintPoint outward)
    {
        Triangle(triangles, (corners.A, corners.B, corners.C), outward);
        Triangle(triangles, (corners.A, corners.C, corners.D), outward);
    }

    /// <summary>Adds a triangle wound clockwise seen from the side that it looks to.</summary>
    /// <param name="triangles">The triangles.</param>
    /// <param name="corners">The corners.</param>
    /// <param name="outward">A direction on the side that it is seen from.</param>
    private static void Triangle(List<HintPoint> triangles, (HintPoint A, HintPoint B, HintPoint C) corners, HintPoint outward)
    {
        (HintPoint a, HintPoint b, HintPoint c) = corners;
        bool clockwise = (c - a).Cross(b - a).Dot(outward) >= 0.0;
        triangles.Add(a);
        triangles.Add(clockwise ? b : c);
        triangles.Add(clockwise ? c : b);
    }

    /// <summary>The four corners of a wall's cross-section at one sample.</summary>
    /// <param name="InnerTop">The top on the inner side.</param>
    /// <param name="OuterTop">The top on the outer side.</param>
    /// <param name="InnerBottom">The bottom on the inner side.</param>
    /// <param name="OuterBottom">The bottom on the outer side.</param>
    private readonly record struct Section(HintPoint InnerTop, HintPoint OuterTop, HintPoint InnerBottom, HintPoint OuterBottom);
}
