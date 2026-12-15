namespace AgentWars.Host.Keys;

/// <summary>The cipher of a system that keeps no key.</summary>
/// <remarks>
/// <para>Purpose: Linux and macOS have no per-user encryption here, so a key lives in memory until the program ends.</para>
/// <para>When to use: <see cref="KeyFile.ChooseCipher"/> picks it on those systems.</para>
/// <para>Expected outcome: <see cref="CanStore"/> is false and nothing is written.</para>
/// <para>Exceptions: Its methods throw <see cref="PlatformNotSupportedException"/>.</para>
/// </remarks>
public sealed class MemoryOnlyCipher : IKeyCipher
{
    /// <inheritdoc />
    public bool CanStore => false;

    /// <inheritdoc />
    public byte[] Encrypt(byte[] plain) => throw new PlatformNotSupportedException("This system keeps no key between runs.");

    /// <inheritdoc />
    public byte[] Decrypt(byte[] stored) => throw new PlatformNotSupportedException("This system keeps no key between runs.");
}
