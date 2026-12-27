using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Style;

/// <summary>Tests the interface's shared sizes.</summary>
/// <remarks>
/// <para>Purpose: A button must never be smaller than the randomize button, and a larger one must stay as it is.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChromeMetricsTests
{
    /// <summary>A small size is raised to the floor on both sides.</summary>
    /// <remarks>
    /// <para>Purpose: The remove button's 18 by 18 becomes 30 by 30.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 30 by 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASmallButtonIsRaisedToTheRandomizeButtonsSize()
    {
        Assert.Equal((30d, 30d), ChromeMetrics.ButtonFloor(18, 18));
    }

    /// <summary>A button of a unit or build pop-up has a floor of two thirds of the others'.</summary>
    /// <remarks>
    /// <para>Purpose: The owner asked for the pop-ups' buttons at 20 by 20 px at least.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: An 18 px button grows to 20 px, and a 24 px one is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APopupsButtonHasTwoThirdsOfTheFloor()
    {
        Assert.Equal(20d, ChromeMetrics.PopupButtonSide, 9);
        Assert.Equal((20d, 24d), ChromeMetrics.ButtonFloor(18, 24, ChromeMetrics.PopupButtonSide));
    }

    /// <summary>A larger size is kept, and only the small side grows.</summary>
    /// <remarks>
    /// <para>Purpose: The floor never lowers a size.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The large side is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALargerSizeIsKeptAndOnlyTheSmallSideGrows()
    {
        Assert.Equal((120d, 46d), ChromeMetrics.ButtonFloor(120, 46));
        Assert.Equal((30d, 80d), ChromeMetrics.ButtonFloor(10, 80));
        Assert.Equal((90d, 30d), ChromeMetrics.ButtonFloor(90, 24));
    }

    /// <summary>A text keeps its own width between the least and the most.</summary>
    /// <remarks>
    /// <para>Purpose: A sentence of 400 px stays on one line.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 400 in a wide area, 300 for a short text and 640 for a long one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DialogTextKeepsItsOwnWidthBetweenTheLeastAndTheMost()
    {
        Assert.Equal(400d, ChromeMetrics.DialogTextWidth(400, 1920));
        Assert.Equal(300d, ChromeMetrics.DialogTextWidth(80, 1920));
        Assert.Equal(640d, ChromeMetrics.DialogTextWidth(2000, 1920));
    }

    /// <summary>The area limits the text, and the width is never negative.</summary>
    /// <remarks>
    /// <para>Purpose: A narrow window wraps the text early, and a tiny one gives no negative width.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The area less 48 on each side's frame and margin, and 0 at the least.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAreaLimitsDialogTextAndTheWidthIsNeverNegative()
    {
        Assert.Equal(452d, ChromeMetrics.DialogTextWidth(600, 500));
        Assert.Equal(0d, ChromeMetrics.DialogTextWidth(600, 20));
        Assert.Equal(300d, ChromeMetrics.DialogTextWidth(double.NaN, 1920));
    }

    /// <summary>A size that is not set counts as nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A zero, a negative value and NaN give the floor.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 30 by 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingSizeGivesTheFloor()
    {
        Assert.Equal((30d, 30d), ChromeMetrics.ButtonFloor(0, 0));
        Assert.Equal((30d, 30d), ChromeMetrics.ButtonFloor(-5, double.NaN));
    }

    /// <summary>Panels round their corners as the selection panel does.</summary>
    [Fact]
    public void EveryPanelHasTheSelectionPanelsRadius() => Assert.Equal(6, ChromeMetrics.PanelRadius);
}
