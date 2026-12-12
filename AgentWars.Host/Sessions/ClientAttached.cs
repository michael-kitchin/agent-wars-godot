namespace AgentWars.Host.Sessions;

/// <summary>A new client connection is ready to be started.</summary>
/// <remarks>
/// <para>Purpose: Moves a connection into the loop's hands, which starts its reader and writer.</para>
/// <para>When to use: Posted by <see cref="HostSession.AttachAsync"/>.</para>
/// <para>Expected outcome: The client is listed and started.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Client">The new connection.</param>
internal sealed record ClientAttached(ClientConnection Client) : SessionEvent;
