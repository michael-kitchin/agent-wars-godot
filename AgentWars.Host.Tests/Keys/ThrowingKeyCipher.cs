using AgentWars.Host.Keys;

namespace AgentWars.Host.Tests.Keys;

/// <summary>A cipher for tests that always fails.</summary>
/// <remarks>
/// <para>Purpose: Proves that a failing cipher leaves the key in memory and the log without content.</para>
/// <para>When to use: In the key file tests.</para>
/// <para>Expected outcome: Both methods throw an exception whose message holds the text it is given.</para>
/// <para>Exceptions: Always.</para>
/// </remarks>
/// <param name="message">The message of the exception, which the log must not repeat.</param>
internal sealed class ThrowingKeyCipher(string message) : IKeyCipher
{
    /// <inheritdoc />
    public bool CanStore => true;

    /// <inheritdoc />
    public byte[] Encrypt(byte[] plain) => throw new System.Security.Cryptography.CryptographicException(message);

    /// <inheritdoc />
    public byte[] Decrypt(byte[] stored) => throw new System.Security.Cryptography.CryptographicException(message);
}
