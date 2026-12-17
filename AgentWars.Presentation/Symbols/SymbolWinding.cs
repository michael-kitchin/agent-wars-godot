using System.Collections.Immutable;

namespace AgentWars.Presentation.Symbols;

/// <summary>The winding number of a point over a set of closed contours.</summary>
/// <remarks>
/// <para>Purpose: SVG's nonzero rule fills a point whose winding number is not 0. This is the standard crossing rule, written apart from the geometry library so that a test can compare the two answers.</para>
/// <para>When to use: By <see cref="SymbolRegion"/> and its tests.</para>
/// <para>Expected outcome: A whole number: positive for contours wound one way, negative for the other.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SymbolWinding
{
    /// <summary>Gives the winding number of a point.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the contour edges that cross the ray from the point toward +X, up for +1 and down for -1.</para>
    /// <para>When to use: For a point that is not on a contour.</para>
    /// <para>Expected outcome: 0 outside every contour.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="contours">The closed contours, each without its first point repeated.</param>
    /// <param name="x">The point's X.</param>
    /// <param name="y">The point's Y.</param>
    public static int WindingNumber(ImmutableArray<ImmutableArray<(double X, double Y)>> contours, double x, double y)
    {
        int winding = 0;
        foreach (ImmutableArray<(double X, double Y)> contour in contours)
        {
            for (int index = 0; index < contour.Length; index++)
            {
                (double X, double Y) from = contour[index];
                (double X, double Y) to = contour[(index + 1) % contour.Length];
                double side = ((to.X - from.X) * (y - from.Y)) - ((x - from.X) * (to.Y - from.Y));
                if (from.Y <= y)
                {
                    if (to.Y > y && side > 0)
                    {
                        winding++;
                    }
                }
                else if (to.Y <= y && side < 0)
                {
                    winding--;
                }
            }
        }

        return winding;
    }
}
