using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the reference's rule for who may see a message.</summary>
/// <remarks>
/// <para>Purpose: Checks the reference's rule for who may see a message.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The first two cases of <c>sideMessages.test.ts</c>. The views of this port narrow the rule further, and their tests come with the views.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SideMessageVisibilityTests
{
    /// <summary>A commander sees only messages it sent or received.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideMessages.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Own messages are visible with fog on or off, and a message between two others is not.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACommanderSeesOnlyMessagesItSentOrReceived()
    {
        SeatId human = new(1);
        SeatId commander = new(2);
        SeatId second = new(3);
        SeatId third = new(4);
        foreach (bool fog in new[] { true, false })
        {
            Assert.True(SideMessageVisibility.IsVisibleTo(MessageViewerKind.Commander, commander, fog, human, commander));
            Assert.True(SideMessageVisibility.IsVisibleTo(MessageViewerKind.Commander, commander, fog, commander, human));
            Assert.False(SideMessageVisibility.IsVisibleTo(MessageViewerKind.Commander, commander, fog, second, third));
        }
    }

    /// <summary>A player sees every message only when fog of war is off.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With fog on a player sees only own messages, with fog off everything, and an observer always everything.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void APlayerSeesEveryMessageOnlyWhenFogOfWarIsOff()
    {
        SeatId human = new(1);
        SeatId first = new(2);
        SeatId second = new(3);

        Assert.True(SideMessageVisibility.IsVisibleTo(MessageViewerKind.Player, human, true, first, human));
        Assert.False(SideMessageVisibility.IsVisibleTo(MessageViewerKind.Player, human, true, first, second));
        Assert.True(SideMessageVisibility.IsVisibleTo(MessageViewerKind.Player, human, false, first, second));
        Assert.True(SideMessageVisibility.IsVisibleTo(MessageViewerKind.Observer, null, true, first, second));
    }

}
