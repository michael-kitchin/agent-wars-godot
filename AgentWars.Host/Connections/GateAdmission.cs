using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Connections;

/// <summary>A connection that the gate let in.</summary>
/// <remarks>
/// <para>Purpose: Hands the signed-in transport and the player's ID to the accept loop, which attaches it to a session.</para>
/// <para>When to use: Returned by <see cref="ConnectionGate.AdmitAsync"/>.</para>
/// <para>Expected outcome: The transport carries game messages, and its line limit is the full one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Transport">The signed-in transport, which the caller now owns.</param>
/// <param name="PlayerId">The ID of the player.</param>
internal sealed record GateAdmission(ITransport<HostMessage, ClientMessage> Transport, string PlayerId);
