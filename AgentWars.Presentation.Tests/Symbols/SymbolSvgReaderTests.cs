using AgentWars.Presentation.Symbols;

namespace AgentWars.Presentation.Tests.Symbols;

/// <summary>Tests the reader of the unit symbols' SVG files.</summary>
/// <remarks>
/// <para>Purpose: The six files must read, the supported commands must give the right points, and anything else must be refused.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SymbolSvgReaderTests
{
    /// <summary>Wraps path data in a file.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The text of an SVG file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="data">The path's data.</param>
    /// <param name="attributes">More attributes of the path.</param>
    private static string Path(string data, string attributes = "") =>
        $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><path {attributes} d=\"{data}\"/></svg>";

    /// <summary>Each of the six files reads.</summary>
    /// <remarks>
    /// <para>Purpose: A file that needs more than the reader supports must fail here.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At least one contour of three points in each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSixFilesRead()
    {
        Assert.Equal(6, UnitSymbols.Names.Length);
        foreach (string name in UnitSymbols.Names)
        {
            SymbolOutline outline = UnitSymbols.Outline(name);
            Assert.NotEmpty(outline.Contours);
            Assert.All(outline.Contours, contour => Assert.True(contour.Length >= 3));
        }
    }

    /// <summary>Lines, horizontals and verticals give their corners.</summary>
    /// <remarks>
    /// <para>Purpose: <c>M L H V Z</c> on a square.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Four corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASquareGivesItsCorners()
    {
        SymbolOutline outline = SymbolSvgReader.Read("square", Path("M1 1H9V9L1 9Z"));
        Assert.Equal([(1.0, 1.0), (9.0, 1.0), (9.0, 9.0), (1.0, 9.0)], outline.Contours.Single());
        Assert.Equal([(1.0, 1.0), (9.0, 1.0), (9.0, 9.0), (1.0, 9.0)], SymbolSvgReader.Read("square", Path("M1 1H9V9H1V1Z")).Contours.Single());
    }

    /// <summary>Pairs that repeat after a line command are more lines, also after a move.</summary>
    /// <remarks>
    /// <para>Purpose: SVG's rule for coordinate sets with no letter.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same points as with letters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RepeatedPairsAreMoreLines()
    {
        Assert.Equal(
            SymbolSvgReader.Read("a", Path("M1 1L9 1L9 9L1 9Z")).Contours.Single(),
            SymbolSvgReader.Read("b", Path("M1 1 9 1 9 9 1 9Z")).Contours.Single());
        Assert.Equal(
            SymbolSvgReader.Read("a", Path("M1 1L9 1L9 9L1 9Z")).Contours.Single(),
            SymbolSvgReader.Read("c", Path("M1 1L9 1 9 9 1 9Z")).Contours.Single());
    }

    /// <summary>Curves are cut within the tolerance of the true curve.</summary>
    /// <remarks>
    /// <para>Purpose: A quadratic and a cubic curve, checked against a fine sampling of the curve.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every flattened point lies on the curve and every chord is within 0.05 of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CurvesFlattenWithinTheTolerance()
    {
        (double X, double Y)[] quadraticCurve = [.. Enumerable.Range(0, 2001).Select(step =>
        {
            double t = step / 2000.0;
            return (10.0 * t, 20.0 * t * (1.0 - t));
        })];
        (double X, double Y)[] cubicCurve = [.. Enumerable.Range(0, 2001).Select(step =>
        {
            double t = step / 2000.0;
            return ((3 * (1 - t) * t * t * 10.0) + (t * t * t * 10.0), (3 * (1 - t) * (1 - t) * t * 10.0) + (3 * (1 - t) * t * t * 10.0));
        })];
        foreach ((string data, (double X, double Y)[] curve) in new[] { ("M0 0Q5 10 10 0Z", quadraticCurve), ("M0 0C0 10 10 10 10 0Z", cubicCurve) })
        {
            var points = SymbolSvgReader.Read("curve", Path(data)).Contours.Single();
            Assert.True(points.Length > 4);
            double worst = 0.0;
            for (int index = 0; index + 1 < points.Length; index++)
            {
                double middleX = (points[index].X + points[index + 1].X) / 2.0;
                double middleY = (points[index].Y + points[index + 1].Y) / 2.0;
                worst = Math.Max(worst, curve.Min(sample => Math.Sqrt(Math.Pow(sample.X - middleX, 2) + Math.Pow(sample.Y - middleY, 2))));
            }

            Assert.True(worst <= SymbolSvgReader.FlatnessTolerance + 1e-3, $"{data} strays {worst}.");
        }
    }

    /// <summary>A rotated rounded rectangle keeps its area.</summary>
    /// <remarks>
    /// <para>Purpose: The area is <c>w*h - (4 - pi) * rx^2</c>, to within a percent.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The shoelace area matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARotatedRoundedRectKeepsItsArea()
    {
        string svg = "<svg viewBox=\"0 0 40 40\"><rect x=\"18\" y=\"4\" width=\"4\" height=\"32\" rx=\"2\" transform=\"rotate(45,20,20)\"/></svg>";
        var points = SymbolSvgReader.Read("r", svg).Contours.Single();
        double area = 0.0;
        for (int index = 0; index < points.Length; index++)
        {
            (double X, double Y) from = points[index];
            (double X, double Y) to = points[(index + 1) % points.Length];
            area += (from.X * to.Y) - (to.X * from.Y);
        }

        double expected = (4.0 * 32.0) - ((4.0 - Math.PI) * 4.0);
        Assert.Equal(expected, Math.Abs(area) / 2.0, expected * 0.01);
    }

    /// <summary>Anything unsupported is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A relative command, another element, another transform and another fill rule must fail loudly.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A <see cref="FormatException"/> for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnsupportedPiecesAreRefused()
    {
        Assert.Throws<FormatException>(() => SymbolSvgReader.Read("x", Path("M1 1l4 0 0 4z")));
        Assert.Throws<FormatException>(() => SymbolSvgReader.Read("x", "<svg viewBox=\"0 0 10 10\"><ellipse cx=\"5\" cy=\"5\" rx=\"2\" ry=\"2\"/></svg>"));
        Assert.Throws<FormatException>(() => SymbolSvgReader.Read("x", "<svg viewBox=\"0 0 10 10\"><rect x=\"1\" y=\"1\" width=\"2\" height=\"2\" transform=\"scale(2)\"/></svg>"));
        Assert.Throws<FormatException>(() => SymbolSvgReader.Read("x", Path("M1 1H9V9Z", "fill-rule=\"evenodd\"")));
    }
}
