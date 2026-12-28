using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the sizes and tab places of a piece.</summary>
/// <remarks>
/// <para>Purpose: The numbers are the Dimension Reference's at a radius of 2.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PieceGeometryTests
{
    /// <summary>Every size is its share of the radius.</summary>
    [Fact]
    public void TheSizesFollowTheRadius()
    {
        Assert.Equal(2.0, PieceGeometry.Radius);
        Assert.Equal(0.38, PieceGeometry.LayerThickness, 9);
        Assert.Equal(0.08, PieceGeometry.Chamfer, 9);
        Assert.Equal(3.2, PieceGeometry.Lift, 9);
        Assert.Equal(0.1, PieceGeometry.StalkRadius, 9);
        Assert.Equal(0.26, PieceGeometry.FootRadius, 9);
        Assert.Equal(5.4, PieceGeometry.ShadowDiameter, 9);
        Assert.Equal(0.55, PieceGeometry.ShadowDarkness);
        Assert.Equal(1.68, PieceGeometry.RingCenter, 9);
        Assert.Equal(0.12, PieceGeometry.RingWidth, 9);
        Assert.Equal(2.9, PieceGeometry.SymbolSquare, 9);
        Assert.Equal(0.9, PieceGeometry.TabRadius, 9);
        Assert.Equal(PieceGeometry.LayerThickness, PieceGeometry.TabThickness);
        Assert.Equal(13.2, PieceGeometry.UndersideHeight(10.0), 9);
    }

    /// <summary>A piece has one layer for each unit, up to twenty.</summary>
    [Fact]
    public void LayersStopAtTwenty()
    {
        foreach ((int count, int layers) in ((int, int)[])[(1, 1), (4, 4), (20, 20), (22, 20), (0, 1)])
        {
            Assert.Equal(layers, PieceGeometry.LayersOf(count));
        }

        Assert.Equal(20 * PieceGeometry.LayerThickness, PieceGeometry.StackHeight(PieceGeometry.LayersOf(22)), 9);
    }

    /// <summary>The count tab is on the rim at the upper right, level with the top of the stack.</summary>
    [Fact]
    public void TheCountTabIsOnTheRimAtTheUpperRight()
    {
        (double x, double y, double z) = PieceGeometry.CountTabCenter(4);
        Assert.Equal(PieceGeometry.Radius, Math.Sqrt((x * x) + (z * z)), 9);
        Assert.Equal(x, -z, 9);
        Assert.True(x > 0.0);
        Assert.Equal(PieceGeometry.StackHeight(4), y, 9);
    }

    /// <summary>The first marker tab is on the near rim, further ones alternate beside it, and no two tabs overlap.</summary>
    [Fact]
    public void MarkerTabsStandAlongTheNearRim()
    {
        (double X, double Y, double Z)[] tabs = [.. Enumerable.Range(0, 3).Select(index => PieceGeometry.MarkerTabCenter(2, index)), PieceGeometry.CountTabCenter(2)];
        Assert.Equal(0.0, tabs[0].X, 9);
        Assert.Equal(PieceGeometry.Radius, tabs[0].Z, 9);
        Assert.True(tabs[1].X < 0.0 && tabs[2].X > 0.0);
        for (int first = 0; first < tabs.Length; first++)
        {
            Assert.Equal(PieceGeometry.StackHeight(2), tabs[first].Y, 9);
            for (int second = first + 1; second < tabs.Length; second++)
            {
                double apart = Math.Sqrt(Math.Pow(tabs[first].X - tabs[second].X, 2) + Math.Pow(tabs[first].Z - tabs[second].Z, 2));
                Assert.True(apart >= 2.0 * PieceGeometry.TabRadius, $"Tabs {first} and {second} are {apart} apart.");
            }
        }
    }

    /// <summary>A tab's text keeps its size until it would leave the tab's ring, and then shrinks.</summary>
    [Fact]
    public void TabTextShrinksOnlyWhenItWouldLeaveTheRing()
    {
        Assert.Equal(1.0, PieceGeometry.TextFit(PieceGeometry.TabTextRoom / 2.0), 9);
        Assert.Equal(0.5, PieceGeometry.TextFit(PieceGeometry.TabTextRoom * 2.0), 9);
        Assert.True(PieceGeometry.TabTextRoom / 2.0 < PieceGeometry.TabRingCenter - (PieceGeometry.RingWidth / 2.0));
    }

    /// <summary>A piece keeps its size up close, grows as the camera goes out, and is 0.7 of a hex wide at the far views.</summary>
    [Fact]
    public void APieceGrowsAtTheFarViews()
    {
        Assert.Equal(1.0, PieceGeometry.ScaleAt(CameraPose.MinDistance), 9);
        Assert.Equal(1.0, PieceGeometry.ScaleAt(CameraPose.CloseDistance), 9);
        Assert.Equal(1.0, PieceGeometry.ScaleAt(double.NaN), 9);
        Assert.Equal(PieceGeometry.FarScale, PieceGeometry.ScaleAt(PieceGeometry.FullGrowthDistance), 9);
        Assert.Equal(PieceGeometry.FarScale, PieceGeometry.ScaleAt(400.0), 9);
        Assert.Equal(0.7, 2.0 * PieceGeometry.Radius * PieceGeometry.FarScale / 10.0, 9);
        double last = 1.0;
        for (double distance = 61.0; distance < PieceGeometry.FullGrowthDistance; distance += 5.0)
        {
            double scale = PieceGeometry.ScaleAt(distance);
            Assert.True(scale > last);
            last = scale;
        }

        // Two grown neighbours, 8.66 units apart across a flat side, still leave ground between them.
        Assert.True(2.0 * PieceGeometry.Radius * PieceGeometry.FarScale < 10.0 * Math.Sqrt(3.0) / 2.0);
    }
}
