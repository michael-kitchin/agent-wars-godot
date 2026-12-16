using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the arc that a flight's line and coin follow.</summary>
/// <remarks>
/// <para>Purpose: The ends do not move, the middle rises by the peak over a flat route, nothing sinks under the ground, the arc is continuous across the parts of a split line and across the seam, and the peak is clamped.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FlightArcTests
{
    /// <summary>The world's width in these tests.</summary>
    private const double Width = 1000.0;

    /// <summary>Makes a straight route along X with a given height of the ground.</summary>
    /// <remarks>
    /// <para>Purpose: A flat route is easy to check.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: One part with a point every unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="length">The length along X.</param>
    /// <param name="start">The first X.</param>
    /// <param name="widths">The part's widths from home.</param>
    /// <param name="height">The ground height of every point.</param>
    private static RoutePart Line(int length, double start = 0.0, int widths = 0, double height = 1.0) =>
        new(0, widths, [.. Enumerable.Range(0, length + 1).Select(index => (start + index, height, 0.0))]);

    /// <summary>The ends keep their heights and the middle rises by the peak.</summary>
    /// <remarks>
    /// <para>Purpose: The basic shape of the arc.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A chord of 40 gives a peak of 8.8 at the middle, and the point count does not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEndsStayAndTheMiddleRisesByThePeak()
    {
        ImmutableArray<RoutePart> raised = FlightArc.Raise([Line(40)], Width);
        ImmutableArray<(double X, double Y, double Z)> points = raised[0].Points;
        Assert.Equal(41, points.Length);
        Assert.Equal(1.0, points[0].Y, 9);
        Assert.Equal(1.0, points[^1].Y, 9);
        Assert.Equal(1.0 + FlightArc.PeakOf(40.0), points[20].Y, 9);
        Assert.Equal(1.0 + 8.8, points[20].Y, 9);
    }

    /// <summary>No point lies below the ground, and a high peak of the ground keeps its height.</summary>
    /// <remarks>
    /// <para>Purpose: The arc is the larger of itself and the ground.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every height is at least the ground's, and a point on a tall hill is not lowered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingSinksUnderTheGround()
    {
        RoutePart source = Line(40) with { Points = [.. Line(40).Points.Select((point, index) => index == 10 ? (point.X, 30.0, point.Z) : point)] };
        ImmutableArray<RoutePart> raised = FlightArc.Raise([source], Width);
        for (int index = 0; index < source.Points.Length; index++)
        {
            Assert.True(raised[0].Points[index].Y >= source.Points[index].Y);
        }

        Assert.Equal(30.0, raised[0].Points[10].Y, 9);
    }

    /// <summary>A line cut into parts at a column's edge gives the same arc as one part.</summary>
    /// <remarks>
    /// <para>Purpose: The arc follows the length of all parts together.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The heights match the single part's, and the last point of one part has the height of the first point of the next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheArcIsContinuousAcrossParts()
    {
        RoutePart whole = Line(40);
        var first = new RoutePart(0, 0, [.. whole.Points.Take(21)]);
        var second = new RoutePart(1, 0, [.. whole.Points.Skip(20)]);
        ImmutableArray<RoutePart> single = FlightArc.Raise([whole], Width);
        ImmutableArray<RoutePart> split = FlightArc.Raise([first, second], Width);
        Assert.Equal(split[0].Points[^1].Y, split[1].Points[0].Y, 9);
        for (int index = 0; index < 21; index++)
        {
            Assert.Equal(single[0].Points[index].Y, split[0].Points[index].Y, 9);
            Assert.Equal(single[0].Points[20 + index].Y, split[1].Points[index].Y, 9);
        }
    }

    /// <summary>A line across the seam has its true length as its chord.</summary>
    /// <remarks>
    /// <para>Purpose: The second part's local X restarts at the other side of the world, so its width count must be put back.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A 40-long line cut at 990 of a 1000-wide world has a chord of 40 and the same peak as one that does not cross.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChordAcrossTheSeamIsTheTrueOne()
    {
        var before = new RoutePart(3, 0, [.. Enumerable.Range(0, 11).Select(index => (980.0 + index, 1.0, 0.0))]);
        var after = new RoutePart(0, 1, [.. Enumerable.Range(0, 31).Select(index => (-1000.0 + 990.0 + 10.0 - 10.0 + index, 1.0, 0.0))]);
        ImmutableArray<RoutePart> parts = [before, after with { Points = [.. Enumerable.Range(0, 31).Select(index => (-10.0 + index, 1.0, 0.0))] }];
        Assert.Equal(40.0, FlightArc.ChordOf(parts, Width), 9);
        ImmutableArray<RoutePart> raised = FlightArc.Raise(parts, Width);
        Assert.Equal(1.0, raised[0].Points[0].Y, 9);
        Assert.Equal(1.0, raised[1].Points[^1].Y, 9);
        double top = raised.SelectMany(part => part.Points).Max(point => point.Y);
        Assert.Equal(1.0 + FlightArc.PeakOf(40.0), top, 1);
    }

    /// <summary>The peak is clamped between 4 and 24.</summary>
    /// <remarks>
    /// <para>Purpose: Short flights still rise, and long ones do not climb out of the picture.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A chord of 5 gives 4, a chord of 500 gives 24, and the coin's height matches at the middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePeakIsClamped()
    {
        Assert.Equal(4.0, FlightArc.PeakOf(5.0), 9);
        Assert.Equal(24.0, FlightArc.PeakOf(500.0), 9);
        Assert.Equal(24.0, FlightArc.HeightAt(0.5, 500.0), 9);
        Assert.Equal(0.0, FlightArc.HeightAt(0.0, 500.0), 9);
        Assert.Equal(0.0, FlightArc.HeightAt(1.0, 500.0), 9);
    }
}
