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
}
