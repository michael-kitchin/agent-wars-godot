using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace AgentWars.Host.Keys;

/// <summary>Encrypts a model key for the Windows user.</summary>
/// <remarks>
/// <para>Purpose: Windows data protection with the current user's scope ties the file to this person on this machine, so a copy of the file is useless elsewhere.</para>
/// <para>When to use: <see cref="KeyFile.ChooseCipher"/> picks it on Windows.</para>
/// <para>Expected outcome: Bytes that only the same Windows user can decrypt.</para>
/// <para>Exceptions: <see cref="PlatformNotSupportedException"/> on other systems, and a <see cref="CryptographicException"/> for damaged bytes or another user's.</para>
/// </remarks>
public sealed class WindowsKeyCipher : IKeyCipher
{
    /// <summary>The text mixed into the encryption, so another program's protected data does not decrypt here.</summary>
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AgentWars commander key v1");

    /// <inheritdoc />
    public bool CanStore => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public byte[] Encrypt(byte[] plain)
    {
        ArgumentNullException.ThrowIfNull(plain);
        return OperatingSystem.IsWindows()
            ? Protect(plain)
            : throw new PlatformNotSupportedException("Windows data protection is not here.");
    }

    /// <inheritdoc />
    public byte[] Decrypt(byte[] stored)
    {
        ArgumentNullException.ThrowIfNull(stored);
        return OperatingSystem.IsWindows()
            ? Unprotect(stored)
            : throw new PlatformNotSupportedException("Windows data protection is not here.");
    }

    /// <summary>Encrypts with the user's scope.</summary>
    /// <remarks>
    /// <para>Purpose: The Windows-only call, kept apart so that the platform guard is on one place.</para>
    /// <para>When to use: By <see cref="Encrypt"/> after its guard.</para>
    /// <para>Expected outcome: The protected bytes.</para>
    /// <para>Exceptions: <see cref="CryptographicException"/> when the system refuses.</para>
    /// </remarks>
    /// <param name="plain">The bytes.</param>
    [SupportedOSPlatform("windows")]
    private static byte[] Protect(byte[] plain) => ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);

    /// <summary>Decrypts with the user's scope.</summary>
    /// <remarks>
    /// <para>Purpose: The Windows-only call, kept apart so that the platform guard is on one place.</para>
    /// <para>When to use: By <see cref="Decrypt"/> after its guard.</para>
    /// <para>Expected outcome: The plain bytes.</para>
    /// <para>Exceptions: <see cref="CryptographicException"/> for damaged bytes or another user's.</para>
    /// </remarks>
    /// <param name="stored">The protected bytes.</param>
    [SupportedOSPlatform("windows")]
    private static byte[] Unprotect(byte[] stored) => ProtectedData.Unprotect(stored, Entropy, DataProtectionScope.CurrentUser);
}
