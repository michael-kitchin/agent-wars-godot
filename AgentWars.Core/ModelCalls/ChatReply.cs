namespace AgentWars.Core.ModelCalls;

/// <summary>What the transport got back.</summary>
/// <remarks>
/// <para>Purpose: Returns a success or a described failure. HTTP, timeout, stall and network failures are returned and never thrown.</para>
/// <para>When to use: Read by the client.</para>
/// <para>Expected outcome: <paramref name="Error"/> is null on success.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Status">The HTTP status, or null when no reply arrived.</param>
/// <param name="Body">The decoded body, empty when there is none.</param>
/// <param name="Error">The text for a player, or null on success.</param>
public sealed record ChatReply(int? Status, string Body, string? Error);
