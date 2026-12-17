using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the turn window, zoom and pan rules.</summary>
/// <remarks>
/// <para>Purpose: Ported case by case from the reference's chartTurnWindow.test.ts, and the zoom and pan cases of matchChartSeries.test.ts. Each test names the reference case in its summary.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChartTurnWindowTests
{
    /// <summary>Lists the turns from one number to another, both included.</summary>
    /// <remarks>
    /// <para>Purpose: The window rules take the list of turns that have data.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The turns in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The first turn.</param>
    /// <param name="last">The last turn.</param>
    private static int[] TurnsFrom(int first, int last) => [.. Enumerable.Range(first, last - first + 1)];

    /// <summary>Reference: the opening window holds 12 turns.</summary>
    /// <remarks>
    /// <para>Purpose: The constant.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpeningWindowHoldsTwelveTurns() => Assert.Equal(12, ChartTurnWindow.InitialVisibleTurns);

    /// <summary>Reference: a short series fills in from its first turn and keeps blank space on the right.</summary>
    /// <remarks>
    /// <para>Purpose: The opening window of short series.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 1 to 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortSeriesFillsInFromItsFirstTurn()
    {
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.InitialTurnWindow([]));
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.InitialTurnWindow([1]));
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.InitialTurnWindow(TurnsFrom(1, 5)));
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.InitialTurnWindow(TurnsFrom(1, 12)));
    }

    /// <summary>Reference: the blank space shrinks as the series grows, and the window slides after turn 12.</summary>
    /// <remarks>
    /// <para>Purpose: The sliding window.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The newest 12 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWindowSlidesAfterTurnTwelve()
    {
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.InitialTurnWindow(TurnsFrom(1, 11)));
        Assert.Equal(new TurnRange(2, 13), ChartTurnWindow.InitialTurnWindow(TurnsFrom(1, 13)));
        Assert.Equal(new TurnRange(29, 40), ChartTurnWindow.InitialTurnWindow(TurnsFrom(1, 40)));
    }

    /// <summary>Reference: a series that starts after turn 1 fills in from its own first turn.</summary>
    /// <remarks>
    /// <para>Purpose: A series that starts late.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Windows from its first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeriesThatStartsAfterTurnOneFillsInFromItsOwnFirstTurn()
    {
        Assert.Equal(new TurnRange(3, 14), ChartTurnWindow.InitialTurnWindow(TurnsFrom(3, 6)));
        Assert.Equal(new TurnRange(9, 20), ChartTurnWindow.InitialTurnWindow(TurnsFrom(3, 20)));
    }

    /// <summary>Reference: the zoom extent is every turn, widened to the opening window for a short series.</summary>
    /// <remarks>
    /// <para>Purpose: The zoom limit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ranges of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheZoomExtentIsEveryTurnWidenedToTheOpeningWindow()
    {
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.ZoomExtentTurnRange([]));
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.ZoomExtentTurnRange(TurnsFrom(1, 5)));
        Assert.Equal(new TurnRange(1, 12), ChartTurnWindow.ZoomExtentTurnRange(TurnsFrom(1, 12)));
        Assert.Equal(new TurnRange(1, 40), ChartTurnWindow.ZoomExtentTurnRange(TurnsFrom(1, 40)));
    }

    /// <summary>Reference: sameTurnRange compares both ends.</summary>
    /// <remarks>
    /// <para>Purpose: Equality of ranges.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True only for equal ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SameTurnRangeComparesBothEnds()
    {
        Assert.True(ChartTurnWindow.SameTurnRange(new TurnRange(1, 12), new TurnRange(1, 12)));
        Assert.False(ChartTurnWindow.SameTurnRange(new TurnRange(1, 12), new TurnRange(2, 12)));
        Assert.False(ChartTurnWindow.SameTurnRange(new TurnRange(1, 12), new TurnRange(1, 13)));
    }

    /// <summary>Reference: the four refresh cases and the 12-turn case.</summary>
    /// <remarks>
    /// <para>Purpose: A refresh follows the opening window, keeps a full zoom-out full, keeps a narrower zoom, and returns to following when it lands on the opening window.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The views of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefreshKeepsTheViewTheRulesSay()
    {
        Assert.Null(ChartTurnWindow.RefreshedTurnView(null, TurnsFrom(1, 30), TurnsFrom(1, 31), 2));
        TurnRange full = ChartTurnWindow.ZoomExtentTurnRange(TurnsFrom(1, 30));
        Assert.Equal(new TurnRange(1, 31), ChartTurnWindow.RefreshedTurnView(full, TurnsFrom(1, 30), TurnsFrom(1, 31), 2));
        var narrow = new TurnRange(5, 10);
        Assert.Equal(narrow, ChartTurnWindow.RefreshedTurnView(narrow, TurnsFrom(1, 30), TurnsFrom(1, 31), 2));
        Assert.Null(ChartTurnWindow.RefreshedTurnView(new TurnRange(19, 30), TurnsFrom(1, 31), TurnsFrom(1, 30), 2));
        Assert.Null(ChartTurnWindow.RefreshedTurnView(null, TurnsFrom(1, 12), TurnsFrom(1, 13), 2));
        Assert.Equal(new TurnRange(2, 13), ChartTurnWindow.InitialTurnWindow(TurnsFrom(1, 13)));
    }

    /// <summary>Reference (matchChartSeries): zoom keeps the anchor, honors the minimum span, and stops at the full range.</summary>
    /// <remarks>
    /// <para>Purpose: The zoom rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ranges of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoomKeepsTheAnchorHonorsTheMinimumSpanAndStopsAtTheFullRange()
    {
        var full = new TurnRange(0, 100);
        Assert.Equal(new TurnRange(25, 75), ChartTurnWindow.ZoomedTurnRange(full, full, 50, 0.5, 2));
        Assert.Equal(new TurnRange(0, 50), ChartTurnWindow.ZoomedTurnRange(full, full, 0, 0.5, 2));
        TurnRange tight = ChartTurnWindow.ZoomedTurnRange(new TurnRange(10, 12), full, 11, 0.1, 2);
        Assert.Equal(2, tight.Max - tight.Min);
        Assert.Equal(full, ChartTurnWindow.ZoomedTurnRange(new TurnRange(25, 75), full, 50, 4, 2));
    }

    /// <summary>Reference (matchChartSeries): pan clamps at the edge and keeps the span.</summary>
    /// <remarks>
    /// <para>Purpose: The pan rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ranges of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PanClampsAtTheEdgeAndKeepsTheSpan()
    {
        var full = new TurnRange(0, 100);
        Assert.Equal(new TurnRange(50, 100), ChartTurnWindow.PannedTurnRange(new TurnRange(50, 100), full, 10));
        Assert.Equal(new TurnRange(25, 45), ChartTurnWindow.PannedTurnRange(new TurnRange(20, 40), full, 5));
        Assert.Equal(new TurnRange(0, 20), ChartTurnWindow.PannedTurnRange(new TurnRange(5, 25), full, -50));
    }

    /// <summary>Whole turns after a zoom (reference: wholeTurnRange of chartZoom.ts).</summary>
    /// <remarks>
    /// <para>Purpose: A view settles on whole turns, at least two wide, inside the full range.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Rounded ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewSettlesOnWholeTurns()
    {
        var full = new TurnRange(1, 40);
        Assert.Equal(new TurnRange(5, 16), ChartTurnWindow.WholeTurnRange(new TurnRange(4.5, 15.2), full));
        Assert.Equal(new TurnRange(10, 12), ChartTurnWindow.WholeTurnRange(new TurnRange(10, 10.4), full));
        Assert.Equal(new TurnRange(30, 40), ChartTurnWindow.WholeTurnRange(new TurnRange(35, 45), full));
    }
}
