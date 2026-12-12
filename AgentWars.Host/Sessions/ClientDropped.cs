namespace AgentWars.Host.Sessions;

/// <summary>A client's connection ended.</summary>
/// <remarks>
/// <para>Purpose: Tells the loop to free the client's seat. Orders it already committed still count for that turn.</para>
/// <para>When to use: Posted by a client's reader when its connection ends, for any reason.</para>
/// <para>Expected outcome: The seat becomes vacant and the connection is disposed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Client">The connection that ended.</param>
internal sealed record ClientDropped(ClientConnection Client) : SessionEvent;
