using System.Collections.Immutable;
using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>The current view for one seat, with every seat's public status.</summary>
/// <remarks>
/// <para>Purpose: The only game data a client receives while the match runs.</para>
/// <para>When to use: Sent to a seat whenever its view or any seat's status changes.</para>
/// <para>Expected outcome: Holds only what the seat may see.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The seat's own view.</param>
/// <param name="Seats">The public status of each seat.</param>
public sealed record SeatViewUpdate(MatchView View, ImmutableArray<SeatStatus> Seats) : HostMessage
{
    /// <summary>Whether this client may change the options for messages and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client whether to offer the controls.</para>
    /// <para>When to use: Read it with each view.</para>
    /// <para>Expected outcome: True only for the client that holds the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanChangeOptions { get; init; }
}
