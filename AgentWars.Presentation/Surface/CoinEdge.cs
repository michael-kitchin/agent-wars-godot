using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The shape of a coin's visible edge.</summary>
/// <remarks>
/// <para>Purpose: A coin that faces the camera exactly shows no side. The edge is a ring at the coin's radius swept by (0, -0.3, 0.5) in the coin's own space, so the camera sees a crescent below the coin. The ring has 48 segments. Its shades run from 0.42 to 0.8 around it, lightest at the upper left, and the far rim has 0.8 of that, so the edge reads as a rounded side without a light.</para>
/// <para>When to use: Once, when the coin kit builds its mesh. The shades are vertex colors, so every seat shares one mesh and only the material's color differs.</para>
/// <para>Expected outcome: Positions, shades and triangle indices of a closed ring of quads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CoinEdge
{
    /// <summary>The number of segments around the ring.</summary>
    public const int Segments = 48;

    /// <summary>The darkest shade of the near rim.</summary>
    public const double DarkestShade = 0.42;

    /// <summary>The lightest shade of the near rim.</summary>
    public const double LightestShade = 0.8;

    /// <summary>The share of the near rim's shade that the far rim has.</summary>
    public const double FarRimShare = 0.8;

    /// <summary>The sweep along the coin's local up, which is toward the coin's back.</summary>
    public const double SweepUp = -0.3;

    /// <summary>The sweep along the coin's local +Z, which points down on the screen.</summary>
    public const double SweepDown = 0.5;

    /// <summary>Gives the vertices of the ring.</summary>
    /// <remarks>
    /// <para>Purpose: The first 48 are the near rim at the face's height, and the next 48 are the far rim, swept from it.</para>
    /// <para>When to use: When building the mesh.</para>
    /// <para>Expected outcome: 96 positions in the coin's own space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radius">The coin's radius.</param>
    /// <param name="faceHeight">The height of the coin's face above its middle.</param>
    public static ImmutableArray<(double X, double Y, double Z)> Positions(double radius, double faceHeight)
    {
        var points = ImmutableArray.CreateBuilder<(double, double, double)>(Segments * 2);
        for (int index = 0; index < Segments; index++)
        {
            (double cos, double sin) = Direction(index);
            points.Add((radius * cos, faceHeight, radius * sin));
        }

        for (int index = 0; index < Segments; index++)
        {
            (double cos, double sin) = Direction(index);
            points.Add((radius * cos, faceHeight + SweepUp, (radius * sin) + SweepDown));
        }

        return points.MoveToImmutable();
    }

    /// <summary>Gives the shade of each vertex.</summary>
    /// <remarks>
    /// <para>Purpose: The body's color is multiplied by it. The light comes from the upper left, which on the coin is toward -X and -Z.</para>
    /// <para>When to use: When building the mesh.</para>
    /// <para>Expected outcome: 96 shades in the order of <see cref="Positions"/>, all below 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<double> Shades()
    {
        var shades = ImmutableArray.CreateBuilder<double>(Segments * 2);
        for (int far = 0; far < 2; far++)
        {
            for (int index = 0; index < Segments; index++)
            {
                (double cos, double sin) = Direction(index);
                double towardLight = ((-cos - sin) / Math.Sqrt(2.0) * 0.5) + 0.5;
                double near = DarkestShade + ((LightestShade - DarkestShade) * towardLight);
                shades.Add(far == 0 ? near : near * FarRimShare);
            }
        }

        return shades.MoveToImmutable();
    }

    /// <summary>Gives the triangles of the ring.</summary>
    /// <remarks>
    /// <para>Purpose: Two triangles for each segment, the last segment joining the first.</para>
    /// <para>When to use: When building the mesh.</para>
    /// <para>Expected outcome: 288 indices into <see cref="Positions"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<int> Indices()
    {
        var indices = ImmutableArray.CreateBuilder<int>(Segments * 6);
        for (int index = 0; index < Segments; index++)
        {
            int next = (index + 1) % Segments;
            indices.AddRange(index, Segments + index, next);
            indices.AddRange(next, Segments + index, Segments + next);
        }

        return indices.MoveToImmutable();
    }

    /// <summary>Gives the direction of a segment around the ring.</summary>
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
