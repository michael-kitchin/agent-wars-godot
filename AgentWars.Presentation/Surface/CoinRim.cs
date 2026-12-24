using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The shape of a coin's rounded rim.</summary>
/// <remarks>
/// <para>Purpose: A ring turned around the coin's axis whose cross-section is a half round. It runs from the face at 0.86 of the radius, up over a crown of 0.06 units, and down to the coin's side at the full radius, so the light can find a lit and a darker side on it. The ring has 48 segments around and 6 steps along the profile, and every vertex has a smooth normal.</para>
/// <para>When to use: Once, when the coin kit builds its mesh. The node that carries it sits at the body's position and turns with the body, as the coin's edge does.</para>
/// <para>Expected outcome: Positions, normals and triangle indices of a closed lathe in the coin's own space.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CoinRim
{
    /// <summary>The share of the radius where the rim starts on the face: a white border of 0.105 of the radius, a quarter thinner than the 0.14 before, at the owner's request.</summary>
    public const double InnerShare = 0.895;

    /// <summary>How far the crown rises above the face, in the coin's local units.</summary>
    public const double Crown = 0.06;

    /// <summary>The number of segments around the axis.</summary>
    public const int Segments = 48;

    /// <summary>The number of steps along the profile.</summary>
    public const int ProfileSteps = 6;

    /// <summary>Gives the vertices of the lathe.</summary>
    /// <remarks>
    /// <para>Purpose: The vertex of profile step <c>s</c> and segment <c>i</c> is at index <c>s * Segments + i</c>.</para>
    /// <para>When to use: When building the mesh.</para>
    /// <para>Expected outcome: <c>(ProfileSteps + 1) * Segments</c> positions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radius">The coin's radius.</param>
    /// <param name="faceHeight">The height of the coin's face above its middle.</param>
    public static ImmutableArray<(double X, double Y, double Z)> Positions(double radius, double faceHeight)
    {
        var points = ImmutableArray.CreateBuilder<(double, double, double)>((ProfileSteps + 1) * Segments);
        for (int step = 0; step <= ProfileSteps; step++)
        {
            double t = (double)step / ProfileSteps;
            double ring = radius * (InnerShare + ((1.0 - InnerShare) * t));
            double height = faceHeight + (Crown * Math.Sin(Math.PI * t));
            for (int index = 0; index < Segments; index++)
            {
                (double cos, double sin) = Direction(index);
                points.Add((ring * cos, height, ring * sin));
            }
        }

        return points.MoveToImmutable();
    }

    /// <summary>Gives the smooth normal of each vertex.</summary>
    /// <remarks>
    /// <para>Purpose: The normal is perpendicular to the profile, so it points inward and up on the near half, straight up at the crown and outward and up on the far half. It never points down.</para>
    /// <para>When to use: When building the mesh.</para>
    /// <para>Expected outcome: Unit vectors in the order of <see cref="Positions"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radius">The coin's radius.</param>
    public static ImmutableArray<(double X, double Y, double Z)> Normals(double radius)
    {
        var normals = ImmutableArray.CreateBuilder<(double, double, double)>((ProfileSteps + 1) * Segments);
        double width = radius * (1.0 - InnerShare);
        for (int step = 0; step <= ProfileSteps; step++)
        {
            double t = (double)step / ProfileSteps;
            double slope = Crown * Math.PI * Math.Cos(Math.PI * t) / width;
            double length = Math.Sqrt((slope * slope) + 1.0);
            double outward = -slope / length;
            double up = 1.0 / length;
            for (int index = 0; index < Segments; index++)
            {
                (double cos, double sin) = Direction(index);
                normals.Add((outward * cos, up, outward * sin));
            }
        }

        return normals.MoveToImmutable();
    }

    /// <summary>Gives the triangles of the lathe.</summary>
    /// <remarks>
    /// <para>Purpose: Two triangles for each quad, the last segment joining the first. They are wound clockwise seen from the side that the normals face, which the engine draws as a front face.</para>
    /// <para>When to use: When building the mesh.</para>
    /// <para>Expected outcome: <c>ProfileSteps * Segments * 6</c> indices into <see cref="Positions"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<int> Indices()
    {
        var indices = ImmutableArray.CreateBuilder<int>(ProfileSteps * Segments * 6);
        for (int step = 0; step < ProfileSteps; step++)
        {
            for (int index = 0; index < Segments; index++)
            {
                int next = (index + 1) % Segments;
                int a = (step * Segments) + index;
                int b = (step * Segments) + next;
                int c = ((step + 1) * Segments) + index;
                int d = ((step + 1) * Segments) + next;
                indices.AddRange(a, c, b);
                indices.AddRange(b, c, d);
            }
        }

        return indices.MoveToImmutable();
    }

    /// <summary>Gives the direction of a segment around the axis.</summary>
    /// <remarks>
    /// <para>Purpose: The cosine and sine of the segment's angle.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: A unit vector in the coin's X and Z.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The segment.</param>
    private static (double Cos, double Sin) Direction(int index)
    {
        double angle = index * 2.0 * Math.PI / Segments;
        return (Math.Cos(angle), Math.Sin(angle));
    }
}
