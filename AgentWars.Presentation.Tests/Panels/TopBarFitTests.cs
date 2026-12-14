using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the shrinking of the side names.</summary>
/// <remarks>
/// <para>Purpose: Six long names must give back exactly the width that the bar is too wide.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TopBarFitTests
{
    /// <summary>Nothing changes without overflow.</summary>
    /// <remarks>
    /// <para>Purpose: A bar with room keeps every name whole.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The natural widths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesStayWholeWithRoom() => Assert.Equal([100f, 80f], TopBarFit.Shrink([100f, 80f], 0f));

    /// <summary>The overflow is shared in proportion.</summary>
    /// <remarks>
    /// <para>Purpose: The widths together lose the overflow.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sum drops by the overflow, and a wider name loses more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOverflowIsTakenInProportion()
    {
        float[] widths = TopBarFit.Shrink([120f, 60f], 45f);
        Assert.Equal(135f, widths.Sum(), 0.01f);
        Assert.Equal(90f, widths[0], 0.01f);
    }

    /// <summary>No name goes below the minimum.</summary>
    /// <remarks>
    /// <para>Purpose: A name keeps a few letters even when the bar is far too wide.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every width is the minimum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesKeepTheirMinimum() => Assert.All(TopBarFit.Shrink([100f, 50f], 1000f), width => Assert.Equal(TopBarFit.MinimumNameWidth, width));
}
