namespace AgentWars.Host.Protocol;

/// <summary>The host's refusal of a client.</summary>
/// <remarks>
/// <para>Purpose: Says in structured facts why a client may not join. It never says more than the client could find out anyway, and it holds no address.</para>
/// <para>When to use: Once, instead of a <see cref="Welcome"/>. The host closes the connection after it.</para>
/// <para>Expected outcome: The client shows <see cref="RefusalTexts.For"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reason">The stable reason.</param>
/// <param name="ProtocolNumber">The host's protocol number.</param>
/// <param name="GameVersion">The host's version of the game.</param>
/// <param name="Detail">The map ID for a missing map, or null.</param>
public sealed record Refused(RefusalReason Reason, int ProtocolNumber, string GameVersion, string? Detail) : SignInHostMessage;
