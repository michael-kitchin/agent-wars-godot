using System.Collections.Immutable;
using AgentWars.Presentation.Symbols;
using NetTopologySuite.Algorithm.Locate;
using NetTopologySuite.Geometries;

namespace AgentWars.Presentation.Tests.Symbols;

/// <summary>Tests the filled region of a symbol.</summary>
/// <remarks>
/// <para>Purpose: The region must be what SVG's nonzero rule fills, which two independent answers check against each other.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SymbolRegionTests
{
    /// <summary>Makes a square contour.</summary>
    /// <remarks>
    /// <para>Purpose: Short hand-made cases.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Four points, wound one way or the other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x0">The left side.</param>
    /// <param name="y0">The top side.</param>
    /// <param name="x1">The right side.</param>
    /// <param name="y1">The bottom side.</param>
    /// <param name="reversed">Whether the contour is wound the other way.</param>
    private static ImmutableArray<(double X, double Y)> Square(double x0, double y0, double x1, double y1, bool reversed = false) =>
        reversed ? [(x0, y0), (x0, y1), (x1, y1), (x1, y0)] : [(x0, y0), (x1, y0), (x1, y1), (x0, y1)];

    /// <summary>Makes an outline of contours.</summary>
    /// <remarks>
    /// <para>Purpose: Short hand-made cases.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An outline with a 10 by 10 view box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="contours">The contours.</param>
    private static SymbolOutline Outline(params ImmutableArray<(double X, double Y)>[] contours) => new("test", (0, 0, 10, 10), [.. contours]);

    /// <summary>The distance from a point to the nearest contour edge.</summary>
    /// <remarks>
    /// <para>Purpose: Points that lie on an edge are left out of the comparison.</para>
    /// <para>When to use: By the grid test.</para>
    /// <para>Expected outcome: A non-negative distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The outline.</param>
    /// <param name="x">The point's X.</param>
    /// <param name="y">The point's Y.</param>
    private static double EdgeDistance(SymbolOutline outline, double x, double y)
    {
        double best = double.MaxValue;
        foreach (ImmutableArray<(double X, double Y)> contour in outline.Contours)
        {
            for (int index = 0; index < contour.Length; index++)
            {
                (double X, double Y) a = contour[index];
                (double X, double Y) b = contour[(index + 1) % contour.Length];
                if (x < Math.Min(a.X, b.X) - 0.06 || x > Math.Max(a.X, b.X) + 0.06 || y < Math.Min(a.Y, b.Y) - 0.06 || y > Math.Max(a.Y, b.Y) + 0.06)
                {
                    continue;
                }

                double dx = b.X - a.X;
                double dy = b.Y - a.Y;
                double length2 = (dx * dx) + (dy * dy);
                double t = length2 == 0.0 ? 0.0 : Math.Clamp((((x - a.X) * dx) + ((y - a.Y) * dy)) / length2, 0.0, 1.0);
                best = Math.Min(best, Math.Sqrt(Math.Pow(x - (a.X + (t * dx)), 2) + Math.Pow(y - (a.Y + (t * dy)), 2)));
            }
        }

        return best;
    }

    /// <summary>The region agrees with the winding number on a grid, for all six files.</summary>
    /// <remarks>
    /// <para>Purpose: Two independent answers to the nonzero rule: the geometry library's region and the crossing rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No grid point away from every contour disagrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRegionFollowsTheNonzeroRuleOnTheSixFiles()
    {
        foreach (string name in UnitSymbols.Names)
        {
            SymbolOutline outline = UnitSymbols.Outline(name);
            var locator = new IndexedPointInAreaLocator(SymbolRegion.Filled(outline));
            (double minX, double minY, double width, double height) = outline.ViewBox;
            int disagreements = 0;
            for (int row = 0; row < 200; row++)
            {
                for (int column = 0; column < 200; column++)
                {
                    double x = minX + ((column + 0.5) / 200.0 * width);
                    double y = minY + ((row + 0.5) / 200.0 * height);
                    if (EdgeDistance(outline, x, y) <= 0.05)
                    {
                        continue;
                    }

                    bool inside = locator.Locate(new Coordinate(x, y)) != Location.Exterior;
                    bool winds = SymbolWinding.WindingNumber(outline.Contours, x, y) != 0;
                    if (inside != winds)
                    {
                        disagreements++;
                    }
                }
            }

            Assert.True(disagreements == 0, $"{name}: {disagreements} grid points disagree.");
        }
    }

    /// <summary>Hand-made overlaps and holes.</summary>
    /// <remarks>
    /// <para>Purpose: Two squares wound the same way give their union, an inner square wound the other way gives a hole, and one wound the same way gives none.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The areas follow the nonzero rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OverlapsAndHolesFollowTheRule()
    {
        Assert.Equal(16.0 + 16.0 - 1.0, SymbolRegion.Filled(Outline(Square(0, 0, 4, 4), Square(3, 3, 7, 7))).Area, 1e-9);
        Assert.Equal(16.0 - 4.0, SymbolRegion.Filled(Outline(Square(0, 0, 4, 4), Square(1, 1, 3, 3, reversed: true))).Area, 1e-9);
        Assert.Equal(16.0, SymbolRegion.Filled(Outline(Square(0, 0, 4, 4), Square(1, 1, 3, 3))).Area, 1e-9);
        Assert.Equal(16.0 - 4.0 + 1.0, SymbolRegion.Filled(Outline(Square(0, 0, 4, 4), Square(1, 1, 3, 3, reversed: true), Square(1.5, 1.5, 2.5, 2.5))).Area, 1e-9);
    }

    /// <summary>The mixed symbol is one polygon.</summary>
    /// <remarks>
    /// <para>Purpose: Its four bars cross, so they fill one connected shape.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A single polygon with no hole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMixedSymbolIsOnePolygon()
    {
        Geometry region = SymbolRegion.Filled(UnitSymbols.Outline("mixed"));
        Assert.Equal(1, region.NumGeometries);
        Assert.Equal(0, ((Polygon)region.GetGeometryN(0)).NumInteriorRings);
    }
}
