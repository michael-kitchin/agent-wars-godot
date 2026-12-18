namespace AgentWars.Host.Protocol;

/// <summary>The host's answer to a client that signed in.</summary>
/// <remarks>
/// <para>Purpose: Gives the player their ID, proves to the client that the host knows the password or the token, and says what the host is doing.</para>
/// <para>When to use: Once, after a sign-in that the gate accepted. The line limit rises when it is sent.</para>
/// <para>Expected outcome: The connection carries game messages from now on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="PlayerId">The ID of the player.</param>
/// <param name="HostProof">The host's proof of the password or the token, or null when the client sent no proof.</param>
/// <param name="Stage">What the host is doing.</param>
public sealed record Welcome(string PlayerId, byte[]? HostProof, SignInStage Stage) : SignInHostMessage;
