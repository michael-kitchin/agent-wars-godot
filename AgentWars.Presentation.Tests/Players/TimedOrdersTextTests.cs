using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>The toast that says what a clock did to the drafts.</summary>
/// <remarks>
/// <para>Purpose: The player learns which orders the host dropped.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: One sentence for one, several and many reasons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TimedOrdersTextTests
{
    /// <summary>One, three and five reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Names at most three reasons and counts the rest.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sentences match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReasonsAreNamedUpToThreeAndTheRestCounted()
    {
        Assert.Equal("Time ran out. The host dropped 1 order from the turn: No route.", TimedOrdersText.Dropped(ClockKindInput.Turn, ["No route."]));
        Assert.Equal("Time ran out. The host dropped 2 orders from the beat: a; b.", TimedOrdersText.Dropped(ClockKindInput.Beat, ["a", "b"]));
        Assert.Equal("Time ran out. The host dropped 5 orders from the turn: a; b; c; and 2 more.", TimedOrdersText.Dropped(ClockKindInput.Turn, ["a", "b", "c", "d", "e"]));
        Assert.Equal("Time ran out. The host dropped 1 order from the turn.", TimedOrdersText.Dropped(ClockKindInput.Turn, []));
    }
}
