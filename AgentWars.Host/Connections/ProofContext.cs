namespace AgentWars.Host.Connections;

/// <summary>What a proof of a sign-in is about, apart from its key.</summary>
/// <remarks>
/// <para>Purpose: Keeps the fields that both sides put into a proof in one place, and refuses a certificate fingerprint that is missing or of the wrong size. The fingerprint comes from the sender's own side of the connection and never from a message, so a certificate swapped on the way gives each side another value.</para>
/// <para>When to use: One for each sign-in, made by the gate and by the sign-in client from the greeting, the request and the transport.</para>
/// <para>Expected outcome: A value whose parts have the sizes that the protocol fixes.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> when a part has the wrong size.</para>
/// </remarks>
public sealed class ProofContext
{
    /// <summary>The size of a certificate fingerprint, in bytes.</summary>
    /// <remarks>
    /// <para>Purpose: A SHA-256 hash.</para>
    /// <para>When to use: Checked by the constructor.</para>
    /// <para>Expected outcome: Thirty-two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int FingerprintBytes = 32;

    /// <summary>The size of a nonce, in bytes.</summary>
    /// <remarks>
    /// <para>Purpose: Both sides send one, so a recorded proof cannot be played again.</para>
    /// <para>When to use: Checked by the constructor.</para>
    /// <para>Expected outcome: Thirty-two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int NonceBytes = 32;

    /// <summary>The size of the salt and of the run's ID, in bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The salt of the password's key and the ID of the host's run are both random.</para>
    /// <para>When to use: Checked by the constructor.</para>
    /// <para>Expected outcome: Sixteen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SaltBytes = 16;

    /// <summary>Makes a context.</summary>
    /// <remarks>
    /// <para>Purpose: Checks every part, with no default for any of them.</para>
    /// <para>When to use: Once for each sign-in on each side.</para>
    /// <para>Expected outcome: A context that holds copies of the parts.</para>
    /// </remarks>
    /// <param name="protocolNumber">The protocol number.</param>
    /// <param name="fingerprint">The fingerprint of the host's certificate as this side sees or uses it, 32 bytes.</param>
    /// <param name="hostNonce">The host's nonce, 32 bytes.</param>
    /// <param name="clientNonce">The client's nonce, 32 bytes.</param>
    /// <param name="salt">The salt of the password's key, 16 bytes.</param>
    /// <param name="runId">The ID of the host's run, 16 bytes.</param>
    /// <exception cref="ArgumentException">A part has the wrong size.</exception>
    public ProofContext(int protocolNumber, byte[] fingerprint, byte[] hostNonce, byte[] clientNonce, byte[] salt, byte[] runId)
    {
        ProtocolNumber = protocolNumber;
        Fingerprint = Copy(fingerprint, FingerprintBytes, nameof(fingerprint));
        HostNonce = Copy(hostNonce, NonceBytes, nameof(hostNonce));
        ClientNonce = Copy(clientNonce, NonceBytes, nameof(clientNonce));
        Salt = Copy(salt, SaltBytes, nameof(salt));
        RunId = Copy(runId, SaltBytes, nameof(runId));
    }

    /// <summary>The protocol number.</summary>
    /// <remarks>
    /// <para>Purpose: A proof is good for one protocol only.</para>
    /// <para>When to use: By <see cref="SignInProof"/>.</para>
    /// <para>Expected outcome: As given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ProtocolNumber { get; }

    /// <summary>The fingerprint of the host's certificate.</summary>
    /// <remarks>
    /// <para>Purpose: Ties a proof to the connection that it was made on.</para>
    /// <para>When to use: By <see cref="SignInProof"/>.</para>
    /// <para>Expected outcome: Thirty-two bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Fingerprint { get; }

    /// <summary>The host's nonce.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a proof good for one greeting only.</para>
    /// <para>When to use: By <see cref="SignInProof"/>.</para>
    /// <para>Expected outcome: Thirty-two bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] HostNonce { get; }

    /// <summary>The client's nonce.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the host's proof good for one request only.</para>
    /// <para>When to use: By <see cref="SignInProof"/>.</para>
    /// <para>Expected outcome: Thirty-two bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] ClientNonce { get; }

    /// <summary>The salt of the password's key.</summary>
    /// <remarks>
    /// <para>Purpose: Ties a proof to the key that the host holds now.</para>
    /// <para>When to use: By <see cref="SignInProof"/>.</para>
    /// <para>Expected outcome: Sixteen bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Salt { get; }

    /// <summary>The ID of the host's run.</summary>
    /// <remarks>
    /// <para>Purpose: Ties a proof to one run of the host.</para>
    /// <para>When to use: By <see cref="SignInProof"/>.</para>
    /// <para>Expected outcome: Sixteen bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] RunId { get; }

    /// <summary>Copies a part and checks its size.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the one check, so each part is tested alike.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A copy.</para>
    /// </remarks>
    /// <param name="value">The part.</param>
    /// <param name="size">The size it must have.</param>
    /// <param name="name">The name of the part, for the exception.</param>
    /// <exception cref="ArgumentException">The part is null or has another size.</exception>
    private static byte[] Copy(byte[] value, int size, string name) =>
        value is { } bytes && bytes.Length == size ? [.. bytes] : throw new ArgumentException("A part of the proof has the wrong size.", name);
}
