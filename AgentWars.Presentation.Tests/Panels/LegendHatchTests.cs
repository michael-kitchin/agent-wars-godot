using AgentWars.Presentation.Board;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the rubble chip's crosshatch.</summary>
/// <remarks>
/// <para>Purpose: The lines must stay inside the chip and keep their angle and spacing.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LegendHatchTests
{
    /// <summary>Every end lies inside the 18 by 12 chip, and every line runs at 45 degrees.</summary>
    [Fact]
    public void LinesStayInsideTheChipAtFortyFiveDegrees()
    {
        var lines = LegendHatch.Lines(18, 12, 4);

        Assert.NotEmpty(lines);
        Assert.All(lines, line =>
        {
            foreach (var end in new[] { line.From, line.To })
            {
                Assert.InRange(end.X, 0.0, 18.0);
                Assert.InRange(end.Y, 0.0, 12.0);
            }

            Assert.Equal(Math.Abs(line.To.X - line.From.X), Math.Abs(line.To.Y - line.From.Y), 9);
        });
    }

    /// <summary>The clipped ends of the first and a middle line are where the box cuts them.</summary>
    [Fact]
    public void LinesAreCutAtTheChipsEdges()
    {
        var lines = LegendHatch.Lines(18, 12, 4);

        // The first offset, -12, only touches the corner, so the first lines are those of offset -8.
        Assert.Equal(new PlaneSegment(new(0, 4), new(4, 0)), lines[0]);
        Assert.Equal(new PlaneSegment(new(0, 8), new(4, 12)), lines[1]);

        // Offset 8 starts inside and is cut at the right edge after 10 px.
        Assert.Contains(new PlaneSegment(new(8, 12), new(18, 2)), lines);
        Assert.Contains(new PlaneSegment(new(8, 0), new(18, 10)), lines);
    }

    /// <summary>A line keeps the spacing of the hatch: offsets four apart.</summary>
    [Fact]
    public void SpacingIsKept()
    {
        var starts = LegendHatch.Lines(18, 12, 4).Where((_, index) => index % 2 == 1).Select(line => line.From.X - line.From.Y).ToArray();

        Assert.All(starts.Zip(starts.Skip(1)), pair => Assert.Equal(4.0, pair.Second - pair.First, 9));
    }
}
