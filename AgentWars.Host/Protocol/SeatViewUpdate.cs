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
public sealed record SeatViewUpdate(MatchView View, ImmutableArray<SeatStatus> Seats) : HostMessage;
