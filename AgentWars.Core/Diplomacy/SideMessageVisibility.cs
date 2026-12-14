using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>The reference's rule for who may see a message between two sides.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideMessageVisibleTo</c> of <c>sideMessages.ts</c>. The views of this port narrow it further, because they never show another human's direct message. See <see cref="MessageViewerKind"/>.</para>
/// <para>When to use: Where a viewer is checked against a message with a sender and a recipient.</para>
/// <para>Expected outcome: Observers see everything, commanders see their own messages, and players see their own, or everything when fog of war is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideMessageVisibility
{
    /// <summary>Tells whether a viewer may see a message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reference's rule in one place.</para>
    /// <para>When to use: When messages are filtered for a viewer.</para>
    /// <para>Expected outcome: True for an observer, for a commander or player who sent or received the message, and for any player when fog of war is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewer">The kind of viewer.</param>
    /// <param name="viewerSeat">The viewer's seat, or null for an observer.</param>
    /// <param name="fogOfWar">Whether fog of war is on.</param>
    /// <param name="from">The sender.</param>
    /// <param name="to">The recipient.</param>
    public static bool IsVisibleTo(MessageViewerKind viewer, SeatId? viewerSeat, bool fogOfWar, SeatId from, SeatId to)
    {
        if (viewer == MessageViewerKind.Observer)
        {
            return true;
        }

        bool own = viewerSeat is { } seat && (seat == from || seat == to);
        return viewer == MessageViewerKind.Commander ? own : !fogOfWar || own;
    }
}
