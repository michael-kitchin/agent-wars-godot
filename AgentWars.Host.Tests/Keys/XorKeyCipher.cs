using AgentWars.Host.Keys;

namespace AgentWars.Host.Tests.Keys;

/// <summary>A cipher for tests that is just enough to hide the plain bytes.</summary>
/// <remarks>
/// <para>Purpose: Proves that the key file stores what the cipher makes and not the key.</para>
/// <para>When to use: In the key file tests.</para>
/// <para>Expected outcome: Every byte is xor-ed with a fixed byte plus its place, and decrypting reverses it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class XorKeyCipher : IKeyCipher
{
    /// <inheritdoc />
    public bool CanStore => true;

    /// <inheritdoc />
    public byte[] Encrypt(byte[] plain) => [.. plain.Select((b, index) => (byte)(b ^ 0x5A ^ index))];

    /// <inheritdoc />
    public byte[] Decrypt(byte[] stored) => [.. stored.Select((b, index) => (byte)(b ^ 0x5A ^ index))];
}
