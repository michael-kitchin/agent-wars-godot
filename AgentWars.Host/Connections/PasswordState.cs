namespace AgentWars.Host.Connections;

/// <summary>The key of the current password with the salt that the greeting carries.</summary>
/// <remarks>
/// <para>Purpose: Keeps the two together, so a sign-in never mixes the key of one password with the salt of another.</para>
/// <para>When to use: Read from <see cref="SignInSecrets.Current"/>.</para>
/// <para>Expected outcome: Never changes after it is made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The key, or null when there is no password.</param>
/// <param name="Salt">The salt, 16 bytes. A random one that stands for nothing while there is no password.</param>
public sealed record PasswordState(PasswordKey? Key, byte[] Salt)
{
    /// <summary>Whether a new player must prove a password.</summary>
    /// <remarks>
    /// <para>Purpose: The greeting says it.</para>
    /// <para>When to use: By the gate.</para>
    /// <para>Expected outcome: True when there is a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Required => Key is not null;
}
