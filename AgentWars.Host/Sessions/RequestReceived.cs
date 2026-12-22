using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>A client sent a request.</summary>
/// <remarks>
/// <para>Purpose: Carries a request into the loop together with the connection it came from, because the host decides the seat from the connection.</para>
/// <para>When to use: Posted by a client's reader.</para>
/// <para>Expected outcome: The loop accepts or rejects the request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Client">The connection that sent it.</param>
/// <param name="Request">The decoded request.</param>
/// <param name="Bytes">The size of its line, which the connection counts until the loop has handled the request. Zero for a client of this process.</param>
internal sealed record RequestReceived(ClientConnection Client, ClientMessage Request, int Bytes = 0) : SessionEvent;
