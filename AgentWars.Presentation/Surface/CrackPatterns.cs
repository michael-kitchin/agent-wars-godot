using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Randomness;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Surface;

/// <summary>The fixed crack patterns of a disk.</summary>
/// <remarks>
/// <para>Purpose: Each level has four patterns that never change between runs.</para>
/// <para>When to use: When a crack mesh is made.</para>
/// <para>Expected outcome: The same lines for the same level and pattern.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CrackPatterns
{
    /// <summary>How many patterns each level has.</summary>
    public const int Variants = 4;

    /// <summary>A stable fraction from a hash and a number.</summary>
    /// <remarks>
    /// <para>Purpose: Mixes the bits so that near seeds differ.</para>
    /// <para>When to use: For patterns and for a unit's choice.</para>
    /// <para>Expected outcome: At least 0 and below 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hash">The hash.</param>
    /// <param name="salt">Which value of it.</param>
    public static double Fraction(uint hash, int salt)
    {
        unchecked
        {
            uint mixed = hash + ((uint)(salt + 1) * 0x9E3779B9u);
            mixed = (mixed ^ (mixed >> 16)) * 0x85EBCA6Bu;
            mixed = (mixed ^ (mixed >> 13)) * 0xC2B2AE35u;
            return (mixed ^ (mixed >> 16)) / 4294967296.0;
        }
    }

    /// <summary>The cracks of one pattern.</summary>
    /// <remarks>
    /// <para>Purpose: Light has two or three short cracks, heavy five or six long ones.</para>
    /// <para>When to use: By <see cref="CrackMesh"/>.</para>
    /// <para>Expected outcome: Empty for no damage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level.</param>
    /// <param name="variant">The pattern, from 0.</param>
    public static ImmutableArray<CrackLine> Of(CrackLevel level, int variant)
    {
        if (level == CrackLevel.None)
        {
            return [];
        }

        bool heavy = level == CrackLevel.Heavy;
        uint seed = StableHash.Of(string.Create(CultureInfo.InvariantCulture, $"crack|{(heavy ? "heavy" : "light")}|{variant}"));
        int count = (heavy ? 5 : 2) + (variant % 2);
        double start = Fraction(seed, 0) * Math.Tau;
        ImmutableArray<CrackLine>.Builder lines = ImmutableArray.CreateBuilder<CrackLine>(count);
        for (int index = 0; index < count; index++)
        {
            lines.Add(Line(unchecked(seed + ((uint)index * 7919u)), start + ((index + ((Fraction(seed, index + 1) - 0.5) * 0.7)) * Math.Tau / count), heavy, index));
        }

        return lines.MoveToImmutable();
    }

    /// <summary>One crack.</summary>
    /// <remarks>
    /// <para>Purpose: Jagged, from the rim inward and down the wall.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The crack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seed">Its own seed.</param>
    /// <param name="angle">Where it starts.</param>
    /// <param name="heavy">The level.</param>
    /// <param name="index">Its number.</param>
    private static CrackLine Line(uint seed, double angle, bool heavy, int index)
    {
        double reach = heavy ? 0.55 + (Fraction(seed, 1) * 0.45) : 0.3 + (Fraction(seed, 2) * 0.3);
        int steps = 4 + (int)Math.Round(reach * 5.0);
        var face = ImmutableArray.CreateBuilder<(double X, double Z)>(steps + 1);
        double bearing = angle;
        for (int step = 0; step <= steps; step++)
        {
            double radius = 1.0 - (reach * step / steps);
            face.Add((radius * Math.Cos(bearing), radius * Math.Sin(bearing)));
            bearing += (Fraction(seed, 10 + step) - 0.5) * 0.34;
        }

        ImmutableArray<(double X, double Z)> points = face.MoveToImmutable();
        double depth = heavy ? (Fraction(seed, 3) < 0.7 ? 1.0 : 0.7) : 0.45 + (Fraction(seed, 4) * 0.4);
        var side = ImmutableArray.CreateBuilder<(double Angle, double Height)>(5);
        double around = angle;
        for (int step = 0; step <= 4; step++)
        {
            side.Add((around, 1.0 - (depth * step / 4)));
            around += (Fraction(seed, 30 + step) - 0.5) * 0.08;
        }

        return new CrackLine(angle, heavy ? 1.7 : 1.0, points, heavy && Fraction(seed, 5) < 0.75 ? Branch(seed, angle, points[points.Length / 2]) : [], side.MoveToImmutable(), heavy && index % 2 == 0);
    }

    /// <summary>A short side crack.</summary>
    /// <remarks>
    /// <para>Purpose: Breaks the straightness of a heavy crack.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: Three points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seed">The seed.</param>
    /// <param name="angle">The angle of the main crack.</param>
    /// <param name="from">Where it leaves the main crack.</param>
    private static ImmutableArray<(double X, double Z)> Branch(uint seed, double angle, (double X, double Z) from)
    {
        double turn = angle + ((Fraction(seed, 6) < 0.5 ? 1.0 : -1.0) * (0.9 + (Fraction(seed, 7) * 0.5)));
        double length = 0.16 + (Fraction(seed, 8) * 0.14);
        (double X, double Z) end = (from.X - (length * Math.Cos(turn)), from.Z - (length * Math.Sin(turn)));
        return [from, (((from.X + end.X) / 2.0) + 0.015, (from.Z + end.Z) / 2.0), end];
    }
}
