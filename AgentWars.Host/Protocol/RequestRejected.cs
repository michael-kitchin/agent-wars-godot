namespace AgentWars.Host.Protocol;

/// <summary>Tells one client that its request changed nothing.</summary>
/// <remarks>
/// <para>Purpose: Explains a refusal to the sender only. The detail never says whether a hidden unit exists.</para>
/// <para>When to use: Sent back to the connection that made the request.</para>
/// <para>Expected outcome: The match state is unchanged.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reason">The stable reason.</param>
/// <param name="Detail">One sentence for a person.</param>
public sealed record RequestRejected(RejectionReason Reason, string Detail) : HostMessage;
