using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the wall of the legend's Fortified chip.</summary>
/// <remarks>
/// <para>Purpose: The chip shows the whole of a level 4 wall inside its box.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LegendWallTests
{
    /// <summary>Every piece is inside the chip and the wall spans it.</summary>
    [Fact]
    public void TheWallFillsTheChip()
    {
        ImmutableArray<ImmutableArray<PlanePoint>> pieces = LegendWall.Pieces(18.0, 12.0);
        PlanePoint[] points = [.. pieces.SelectMany(piece => piece)];

        // Six runs of the curtain wall and two arms of each of six bastions.
        Assert.Equal(6 + (6 * 2), pieces.Length);
        Assert.All(points, point =>
        {
            Assert.InRange(point.X, -1e-9, 18.0 + 1e-9);
            Assert.InRange(point.Y, -1e-9, 12.0 + 1e-9);
        });
        Assert.Equal(12.0, points.Max(point => point.Y) - points.Min(point => point.Y), 9);
    }
}
