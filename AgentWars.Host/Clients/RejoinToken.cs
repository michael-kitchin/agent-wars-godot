namespace AgentWars.Host.Clients;

/// <summary>What a player keeps to come back to a seat.</summary>
/// <remarks>
/// <para>Purpose: Holds the ID of the run that issued the token, the player's ID and the token. The token is the key of the proof that replaces the password, so it is never sent, logged or shown.</para>
/// <para>When to use: In a <see cref="SignInAttempt"/> of a player who held a seat before.</para>
/// <para>Expected outcome: Never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="RunId">The ID of the host's run that issued the token, 16 bytes.</param>
/// <param name="PlayerId">The player's ID at that host.</param>
/// <param name="Token">The token, 32 bytes.</param>
public sealed record RejoinToken(byte[] RunId, string PlayerId, byte[] Token);
