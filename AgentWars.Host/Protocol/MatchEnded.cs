using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>Ends the match for one client and carries its final view.</summary>
/// <remarks>
/// <para>Purpose: Sent after the last turn instead of another planning view.</para>
/// <para>When to use: Once to each seated client when the match ends.</para>
/// <para>Expected outcome: The client's turn number is one past the last turn played.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="FinalView">The seat's own final view.</param>
public sealed record MatchEnded(MatchView FinalView) : HostMessage
{
    /// <summary>Tells whether the final view is an observer's.</summary>
    /// <remarks>
    /// <para>Purpose: A client that holds a seat and also observes gets one message, so the message must say which view it holds.</para>
    /// <para>When to use: Read by clients when they show the end.</para>
    /// <para>Expected outcome: True for an observer's final view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsObserver { get; init; }

    /// <summary>The seat that an observer's final view belongs to, or null for every side.</summary>
    /// <remarks>
    /// <para>Purpose: Says whose view <see cref="FinalView"/> is, when <see cref="IsObserver"/> is true. When it is null, nothing may read the view's seat.</para>
    /// <para>When to use: Read by clients when they show the end.</para>
    /// <para>Expected outcome: Null for a seat's own final view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? ViewAs { get; init; }
}
