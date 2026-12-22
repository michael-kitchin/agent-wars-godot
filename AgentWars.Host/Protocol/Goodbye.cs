namespace AgentWars.Host.Protocol;

/// <summary>The last message that the host sends on a connection.</summary>
/// <remarks>
/// <para>Purpose: Tells a client why the host ends the connection, so that the client can show the reason and does not try to come back when it could not.</para>
/// <para>When to use: Before the host closes a connection that it chose to end: at the end of a session, on a removal and on a replacement.</para>
/// <para>Expected outcome: The client reads it, and the connection closes after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reason">Why the host ends the connection.</param>
public sealed record Goodbye(GoodbyeReason Reason) : HostMessage;
