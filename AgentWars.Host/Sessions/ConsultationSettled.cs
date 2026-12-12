using AgentWars.Core.Orders;

namespace AgentWars.Host.Sessions;

/// <summary>An AI seat's consultation finished.</summary>
/// <remarks>
/// <para>Purpose: Brings the commander's answer, or an empty one after a timeout or failure, into the loop.</para>
/// <para>When to use: Posted when a consultation settles.</para>
/// <para>Expected outcome: The seat's orders are committed for the current turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Envelope">The seat's orders, possibly none.</param>
internal sealed record ConsultationSettled(OrderEnvelope Envelope) : SessionEvent;
