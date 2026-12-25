using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the sizes and the opening rule of the charts dialog.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's chartsDialogState.test.ts, with the strip row-height rule.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChartsLayoutTests
{
    /// <summary>Reference: the dialog opens only with a match and no other modal.</summary>
    /// <remarks>
    /// <para>Purpose: The opening rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True only for a loaded match with no blocking dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDialogOpensOnlyWithAMatchAndNoBlockingDialog()
    {
        Assert.True(ChartsOpening.MayOpen(true, false));
        Assert.False(ChartsOpening.MayOpen(false, false));
        Assert.False(ChartsOpening.MayOpen(true, true));
    }

    /// <summary>Reference: a chart block is a quarter of the dialog and the plot is what the title row leaves.</summary>
    /// <remarks>
    /// <para>Purpose: The block sizes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The numbers of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABlockIsAQuarterOfTheDialogAndThePlotIsWhatTheTitleRowLeaves()
    {
        Assert.Equal(200, ChartsLayout.BlockHeight(800));
        Assert.Equal(168, ChartsLayout.PlotHeight(800, 32));
        Assert.Equal(18, ChartsLayout.PlotHeight(200, 32));
        Assert.Equal(0, ChartsLayout.PlotHeight(100, 32));
    }

    /// <summary>The row height of a strip (stripTimelineCore.ts).</summary>
    /// <remarks>
    /// <para>Purpose: Rows are 22 pixels and shrink to no less than 10.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 22 with few rows, less with many, never under 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StripRowsAreTwentyTwoPixelsAndShrinkToTen()
    {
        Assert.Equal(22, ChartsLayout.StripRowHeight(300, 3));
        Assert.Equal(13, ChartsLayout.StripRowHeight(18 + 13 * 5, 5));
        Assert.Equal(10, ChartsLayout.StripRowHeight(60, 6));
        Assert.Equal(22, ChartsLayout.StripRowHeight(300, 0));
    }

    /// <summary>The stacks take as many equal columns as fit, up to one each.</summary>
    [Fact]
    public void TheStacksTakeAsManyColumnsAsFit()
    {
        Assert.Equal(4, ChartsLayout.StackColumns(1200f, 260f, 16f, 4));
        Assert.Equal(3, ChartsLayout.StackColumns(812f, 260f, 16f, 6));
        Assert.Equal(2, ChartsLayout.StackColumns(811f, 260f, 16f, 6));
        Assert.Equal(1, ChartsLayout.StackColumns(100f, 260f, 16f, 3));
        Assert.Equal(1, ChartsLayout.StackColumns(1200f, 260f, 16f, 0));
    }
}
