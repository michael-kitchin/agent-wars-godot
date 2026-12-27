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
}
