using System.Collections.Immutable;
using AgentWars.Presentation.Splash;

namespace AgentWars.Presentation.Tests.Splash;

/// <summary>Tests the flattening of a glyph's curves.</summary>
/// <remarks>
/// <para>Purpose: Proves the lines, the curves, the implied points and the dropped repeats.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GlyphFlatteningTests
{
    /// <summary>The tolerance of these tests.</summary>
    private const double Tolerance = 0.001;

    /// <summary>A contour of straight lines keeps its corners.</summary>
    /// <remarks>
    /// <para>Purpose: Straight edges add no points.</para>
    /// <para>When to use: Run after a change to the walk.</para>
    /// <para>Expected outcome: The four corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASquareStaysFourPoints()
    {
        ImmutableArray<(double X, double Y)> flat = GlyphFlattening.Flatten(On((0, 0), (1, 0), (1, 1), (0, 1)), Tolerance);

        Assert.Equal([(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)], flat);
    }

    /// <summary>A repeated last point is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: A zero-length edge would make a wall with no direction.</para>
    /// <para>When to use: Run after a change to the clean-up.</para>
    /// <para>Expected outcome: The corners without the repeat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RepeatedPointsAreDropped()
    {
        ImmutableArray<(double X, double Y)> flat = GlyphFlattening.Flatten(On((0, 0), (1, 0), (1, 0), (1, 1), (0, 0)), Tolerance);

        Assert.Equal([(0.0, 0.0), (1.0, 0.0), (1.0, 1.0)], flat);
    }

    /// <summary>A conic arc gives points on its curve.</summary>
    /// <remarks>
    /// <para>Purpose: The segments must follow the curve within the tolerance.</para>
    /// <para>When to use: Run after a change to the halving.</para>
    /// <para>Expected outcome: Every point of the arc on the parabola, and the segments close to it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AConicArcFollowsItsCurve()
    {
        var contour = new GlyphContour([(0, 0, GlyphPointKind.OnCurve), (1, 2, GlyphPointKind.Conic), (2, 0, GlyphPointKind.OnCurve)]);

        ImmutableArray<(double X, double Y)> flat = GlyphFlattening.Flatten(contour, Tolerance);

        // The curve from (0, 0) past (1, 2) to (2, 0) is y = 2x - x².
        Assert.True(flat.Length > 8);
        Assert.All(flat, point => Assert.Equal((2 * point.X) - (point.X * point.X), point.Y, 9));
        for (int index = 1; index < flat.Length; index++)
        {
            double x = (flat[index - 1].X + flat[index].X) / 2.0;
            double y = (flat[index - 1].Y + flat[index].Y) / 2.0;
            Assert.True(Math.Abs(((2 * x) - (x * x)) - y) <= Tolerance);
        }
    }

    /// <summary>Two conic points in a row have a point midway between them.</summary>
    /// <remarks>
    /// <para>Purpose: TrueType leaves that point out.</para>
    /// <para>When to use: Run after a change to the implied points.</para>
    /// <para>Expected outcome: The midpoint is among the points, also across the closing edge and with no on-curve point at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoConicPointsImplyTheirMiddle()
    {
        var contour = new GlyphContour([(1, 0, GlyphPointKind.Conic), (1, 1, GlyphPointKind.Conic), (-1, 1, GlyphPointKind.Conic), (-1, 0, GlyphPointKind.Conic)]);

        ImmutableArray<(double X, double Y)> flat = GlyphFlattening.Flatten(contour, Tolerance);

        Assert.Contains((1.0, 0.5), flat);
        Assert.Contains((0.0, 1.0), flat);
        Assert.Contains((-1.0, 0.5), flat);
        Assert.Contains((0.0, 0.0), flat);
        Assert.NotEqual(flat[0], flat[^1]);
    }

    /// <summary>A cubic curve ends where it should.</summary>
    /// <remarks>
    /// <para>Purpose: Fonts with cubic curves flatten too.</para>
    /// <para>When to use: Run after a change to the walk.</para>
    /// <para>Expected outcome: The curve's middle point is among the segments' ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACubicCurveFollowsItsControls()
    {
        var contour = new GlyphContour([(0, 0, GlyphPointKind.OnCurve), (0, 1, GlyphPointKind.Cubic), (1, 1, GlyphPointKind.Cubic), (1, 0, GlyphPointKind.OnCurve)]);

        ImmutableArray<(double X, double Y)> flat = GlyphFlattening.Flatten(contour, Tolerance);

        Assert.Contains((0.5, 0.75), flat);
        Assert.Equal((1.0, 0.0), flat[^1]);
    }

    /// <summary>A tolerance of 0 is refused.</summary>
    /// <remarks>
    /// <para>Purpose: No halving would ever end.</para>
    /// <para>When to use: Run after a change to the checks.</para>
    /// <para>Expected outcome: An argument exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AToleranceOfZeroIsRefused() => Assert.Throws<ArgumentOutOfRangeException>(() => GlyphFlattening.Flatten(On((0, 0), (1, 0), (1, 1)), 0.0));

    /// <summary>Makes a contour of straight lines.</summary>
    /// <remarks>
    /// <para>Purpose: The tests' plain shapes.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A contour of on-curve points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The corners.</param>
    /// <returns>The contour.</returns>
    private static GlyphContour On(params (double X, double Y)[] points) => new([.. points.Select(point => (point.X, point.Y, GlyphPointKind.OnCurve))]);
}
