using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Tests what a Match tab row says about its check state.</summary>
/// <remarks>
/// <para>Purpose: Proves that the page can read a check box's state without comparing a word.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchTabRowTests
{
    /// <summary>Checks that only an On check row is on.</summary>
    /// <remarks>
    /// <para>Purpose: A list row whose choice is named On must not become a ticked box.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: On and check is on, Off is off, and a list row reading On is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyACheckRowReadingOnIsOn()
    {
        Assert.True(new MatchTabRow("A", "A", MatchTabRow.OnValue, "tip", true).IsOn);
        Assert.False(new MatchTabRow("A", "A", MatchTabRow.OffValue, "tip", true).IsOn);
        Assert.False(new MatchTabRow("A", "A", MatchTabRow.OnValue, "tip").IsOn);
    }
}
