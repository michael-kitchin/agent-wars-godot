using System.Security.Cryptography;
using System.Text;

namespace AgentWars.Host.Connections;

/// <summary>A password stretched into a key.</summary>
/// <remarks>
/// <para>Purpose: Stretches the password once with PBKDF2 over SHA-512 (210,000 rounds, 32 bytes, fixed by the protocol), so that every guess costs about a third of a second, and each sign-in afterwards costs only a hash. The password itself is not kept.</para>
/// <para>When to use: The host makes one for each run and each new password. A client makes one from the password and the salt of the greeting, outside every loop and off the main thread.</para>
/// <para>Expected outcome: The same key for the same password and salt.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PasswordKey
{
    /// <summary>The fewest characters of a password.</summary>
    /// <remarks>
    /// <para>Purpose: An empty password is no password.</para>
    /// <para>When to use: By <see cref="IsUsable"/>.</para>
    /// <para>Expected outcome: One.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinLength = 1;

    /// <summary>The most characters of a password.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the work and the memory that a password can cost.</para>
    /// <para>When to use: By <see cref="IsUsable"/>.</para>
    /// <para>Expected outcome: Sixty-four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLength = 64;

    /// <summary>The number of rounds of PBKDF2.</summary>
    /// <remarks>
    /// <para>Purpose: The advised number for SHA-512, fixed by the protocol so both sides get the same key.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: 210,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Rounds = 210_000;

    /// <summary>The stretched key.</summary>
    /// <remarks>
    /// <para>Purpose: The secret of the proofs.</para>
    /// <para>When to use: Read through <see cref="Bytes"/>.</para>
    /// <para>Expected outcome: Thirty-two bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly byte[] _key;

    /// <summary>Wraps a key and its salt.</summary>
    /// <remarks>
    /// <para>Purpose: Holds them together.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A key.</para>
    /// </remarks>
    /// <param name="key">The stretched key.</param>
    /// <param name="salt">The salt.</param>
    private PasswordKey(byte[] key, byte[] salt)
    {
        _key = key;
        Salt = salt;
    }

    /// <summary>The salt that the key was made with.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the greeting, so a client can make the same key.</para>
    /// <para>When to use: In the greeting and in proofs.</para>
    /// <para>Expected outcome: Sixteen bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Salt { get; }

    /// <summary>The key's bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The key of <see cref="SignInProof.Create"/>.</para>
    /// <para>When to use: Only to make or check a proof.</para>
    /// <para>Expected outcome: Thirty-two bytes. Never log or send them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Bytes => _key;

    /// <summary>Tells whether a password may be used.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the length rule once.</para>
    /// <para>When to use: Before a password is stretched.</para>
    /// <para>Expected outcome: True for 1 to 64 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="password">The password.</param>
    public static bool IsUsable(string? password) => password is { Length: >= MinLength and <= MaxLength };

    /// <summary>Stretches a password with a salt.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the key. It takes about a third of a second, so call it off the main thread.</para>
    /// <para>When to use: By a client with the salt of the greeting.</para>
    /// <para>Expected outcome: The key.</para>
    /// </remarks>
    /// <param name="password">The password, 1 to 64 characters.</param>
    /// <param name="salt">The salt, 16 bytes.</param>
    /// <exception cref="ArgumentException">The password or the salt has a size that is not allowed.</exception>
    public static PasswordKey Create(string password, byte[] salt)
    {
        if (!IsUsable(password))
        {
            throw new ArgumentException("A password has 1 to 64 characters.", nameof(password));
        }

        if (salt is null || salt.Length != ProofContext.SaltBytes)
        {
            throw new ArgumentException("A salt has 16 bytes.", nameof(salt));
        }

        byte[] key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, Rounds, HashAlgorithmName.SHA512, SignInProof.Bytes);
        return new PasswordKey(key, [.. salt]);
    }

    /// <summary>Stretches a password with a new random salt.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the host's key for a run, or for a new password.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: The key with its fresh salt.</para>
    /// </remarks>
    /// <param name="password">The password, 1 to 64 characters.</param>
    /// <exception cref="ArgumentException">The password has a size that is not allowed.</exception>
    public static PasswordKey CreateWithRandomSalt(string password) => Create(password, RandomNumberGenerator.GetBytes(ProofContext.SaltBytes));
}
