namespace AgentWars.Host.Protocol;

/// <summary>The first message of a host, sent before the client says anything.</summary>
/// <remarks>
/// <para>Purpose: Gives the client what it needs to build a proof, and what it needs to decide whether to go on: the versions, whether a password is needed, the host's random nonce, the salt of the password's key and the ID of this run of the host. It says nothing about the match.</para>
/// <para>When to use: Once, right after the handshake.</para>
/// <para>Expected outcome: The client answers with a <see cref="SignInRequest"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ProtocolNumber">The number of the protocol that the host speaks.</param>
/// <param name="GameVersion">The version of the game that the host runs.</param>
/// <param name="PasswordRequired">Whether a new player must prove a password.</param>
/// <param name="Nonce">The host's random nonce, 32 bytes.</param>
/// <param name="Salt">The salt of the password's key, 16 bytes.</param>
/// <param name="RunId">The random ID of this run of the host, 16 bytes.</param>
public sealed record Greeting(int ProtocolNumber, string GameVersion, bool PasswordRequired, byte[] Nonce, byte[] Salt, byte[] RunId) : SignInHostMessage;
