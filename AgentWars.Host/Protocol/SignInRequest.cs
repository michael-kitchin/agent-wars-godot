namespace AgentWars.Host.Protocol;

/// <summary>A client's answer to the greeting.</summary>
/// <remarks>
/// <para>Purpose: Names the player and carries one proof: of the password for a new player, or of the token for a player who rejoins. Neither the password nor the token is ever sent.</para>
/// <para>When to use: Once, after the greeting.</para>
/// <para>Expected outcome: The host answers with a <see cref="Welcome"/> or a <see cref="Refused"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ProtocolNumber">The number of the protocol that the client speaks.</param>
/// <param name="GameVersion">The version of the game that the client runs.</param>
/// <param name="Name">The name that the player chose. The host cleans it.</param>
/// <param name="Nonce">The client's random nonce, 32 bytes.</param>
/// <param name="MapIds">The IDs of the maps that the client has installed.</param>
/// <param name="PasswordProof">The proof of the password, or null when the client sends none.</param>
/// <param name="PlayerId">The ID of the player who rejoins, or null for a new player.</param>
/// <param name="TokenProof">The proof of the player's token, or null for a new player.</param>
public sealed record SignInRequest(
    int ProtocolNumber,
    string GameVersion,
    string Name,
    byte[] Nonce,
    IReadOnlyList<string> MapIds,
    byte[]? PasswordProof,
    string? PlayerId,
    byte[]? TokenProof) : SignInClientMessage;
