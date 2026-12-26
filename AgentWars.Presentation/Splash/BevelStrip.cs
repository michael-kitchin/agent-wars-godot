using System.Collections.Immutable;

namespace AgentWars.Presentation.Splash;

/// <summary>Joins two closed rings, one inside the chamfer of the other, into a strip of triangles.</summary>
/// <remarks>
/// <para>Purpose: A shrunk ring does not have the same points as the ring it came from, so the two are walked together.</para>
/// <para>When to use: By <see cref="ChamferedLetters"/> for each bevel.</para>
/// <para>Expected outcome: One triangle for each step along either ring, and the strip closed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BevelStrip
{
    /// <summary>Walks both rings and gives the triangles between them.</summary>
    /// <remarks>
    /// <para>Purpose: Starts at the inner point nearest to the outer ring's first point, and at each step advances along the ring whose next point is
    /// nearer to the point held on the other ring.</para>
    /// <para>When to use: With both rings wound the same way around.</para>
    /// <para>Expected outcome: As many triangles as both rings have points. Each corner is an index into the outer ring, or into the inner ring when it
    /// is flagged inner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outer">The whole ring, the first point not repeated.</param>
    /// <param name="inner">The shrunk ring, wound the same way.</param>
    /// <returns>The triangles.</returns>
    public static ImmutableArray<((int Index, bool Inner) A, (int Index, bool Inner) B, (int Index, bool Inner) C)> Walk(
        IReadOnlyList<(double X, double Y)> outer,
        IReadOnlyList<(double X, double Y)> inner)
    {
        int start = 0;
        for (int index = 1; index < inner.Count; index++)
        {
            start = Distance(outer[0], inner[index]) < Distance(outer[0], inner[start]) ? index : start;
        }

        var triangles = ImmutableArray.CreateBuilder<((int Index, bool Inner) A, (int Index, bool Inner) B, (int Index, bool Inner) C)>(outer.Count + inner.Count);
        int outerSteps = 0;
        int innerSteps = 0;
        while (outerSteps < outer.Count || innerSteps < inner.Count)
        {
            int here = outerSteps % outer.Count;
            int there = (start + innerSteps) % inner.Count;
            int nextOuter = (outerSteps + 1) % outer.Count;
            int nextInner = (start + innerSteps + 1) % inner.Count;
            bool advanceOuter = innerSteps == inner.Count
                || (outerSteps < outer.Count && Distance(outer[nextOuter], inner[there]) <= Distance(outer[here], inner[nextInner]));
            if (advanceOuter)
            {
                triangles.Add(((here, false), (nextOuter, false), (there, true)));
                outerSteps++;
            }
            else
            {
                triangles.Add(((here, false), (nextInner, true), (there, true)));
                innerSteps++;
            }
        }

        return triangles.ToImmutable();
    }

    /// <summary>Gets the distance between two points.</summary>
    /// <remarks>
    /// <para>Purpose: The measure of the walk.</para>
    /// <para>When to use: By <see cref="Walk"/>.</para>
    /// <para>Expected outcome: The distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">One point.</param>
    /// <param name="b">The other.</param>
    /// <returns>The distance.</returns>
    private static double Distance((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
