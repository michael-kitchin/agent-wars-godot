using System.Security.Cryptography;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Connections;

/// <summary>What a host knows that a sign-in is checked against.</summary>
/// <remarks>
/// <para>Purpose: Holds the ID of this run of the host and the key of the current password. A new password makes a new key with a new salt, and the greeting always carries the current salt.</para>
/// <para>When to use: One for each run of a host, shared by the gate.</para>
/// <para>Expected outcome: Without a password the greeting says so and the salt is a random one that stands for nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SignInSecrets
{
    /// <summary>The salt that the greeting carries while there is no password.</summary>
    /// <remarks>
    /// <para>Purpose: The greeting always carries a salt, so its shape tells nothing.</para>
    /// <para>When to use: By <see cref="Salt"/>.</para>
    /// <para>Expected outcome: Sixteen random bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly byte[] _unusedSalt = RandomNumberGenerator.GetBytes(ProofContext.SaltBytes);

    /// <summary>The current key and salt, replaced as one value.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a sign-in read a key and its salt together.</para>
    /// <para>When to use: Read and written through <see cref="Current"/>.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PasswordState _state = null!;

    /// <summary>Makes the secrets of a run.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the run's random ID and stretches the password, if there is one.</para>
    /// <para>When to use: Once for each run of a host. Stretching takes about a third of a second.</para>
    /// <para>Expected outcome: The secrets.</para>
    /// </remarks>
    /// <param name="password">The password, 1 to 64 characters, or null for none.</param>
    /// <exception cref="ArgumentException">The password has a size that is not allowed.</exception>
    public SignInSecrets(string? password)
    {
        RunId = RandomNumberGenerator.GetBytes(ProofContext.SaltBytes);
        SetPassword(password);
    }

    /// <summary>The random ID of this run.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client tell that a host is another run.</para>
    /// <para>When to use: In the greeting and in proofs.</para>
    /// <para>Expected outcome: Sixteen bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] RunId { get; }

    /// <summary>The key and the salt that a sign-in uses, read together.</summary>
    /// <remarks>
    /// <para>Purpose: A sign-in that reads the key and the salt in two steps could see a key of one password and the salt of another when the host changes it in between.</para>
    /// <para>When to use: Once at the start of each sign-in.</para>
    /// <para>Expected outcome: A whole state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PasswordState Current => Volatile.Read(ref _state);

    /// <summary>Changes the password.</summary>
    /// <remarks>
    /// <para>Purpose: A new password gets a new key with a new salt. Later sign-ins use it, and players who are in stay in.</para>
    /// <para>When to use: When the host sets or clears the password.</para>
    /// <para>Expected outcome: The key is replaced.</para>
    /// </remarks>
    /// <param name="password">The password, 1 to 64 characters, or null or empty for none.</param>
    /// <exception cref="ArgumentException">The password has a size that is not allowed.</exception>
    public void SetPassword(string? password)
    {
        PasswordKey? key = string.IsNullOrEmpty(password) ? null : PasswordKey.CreateWithRandomSalt(password);
        Volatile.Write(ref _state, new PasswordState(key, key?.Salt ?? _unusedSalt));
    }
}
