using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>A client's request to watch the match without giving orders.</summary>
/// <remarks>
/// <para>Purpose: An observer sees every side, or what one seat sees. The host refuses it while any human seat is still playing, vacant ones included. A second request changes the view at once and keeps what the observer already asked for this turn.</para>
/// <para>When to use: By a client of a match with no human playing: an all-AI match, or one whose humans are all knocked out.</para>
/// <para>Expected outcome: An <see cref="ObserverViewUpdate"/>, or a rejection with <see cref="RejectionReason.ObserveRefused"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ViewAs">The seat to watch as, which must exist and still be playing, or null for every side.</param>
public sealed record ObserveRequest(SeatId? ViewAs) : ClientMessage;
