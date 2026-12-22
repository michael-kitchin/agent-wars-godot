using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AgentWars.Host.Connections;

/// <summary>Makes and checks the proofs of a sign-in.</summary>
/// <remarks>
/// <para>Purpose: A proof is an HMAC-SHA-256 under a secret key (the password's stretched key, or the token) over the fields of <see cref="ProofContext"/>, a label for its <see cref="ProofKind"/>, and the player's ID when there is one. Each field is written with its length first, so two different lists of fields never give the same bytes.</para>
/// <para>When to use: By the gate and by the sign-in client, each with the fingerprint of its own side of the connection.</para>
/// <para>Expected outcome: The same proof on both sides when they share the secret, the nonces and the certificate, and different bytes in every other case.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SignInProof
{
    /// <summary>The size of a proof, in bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The size of an HMAC-SHA-256.</para>
    /// <para>When to use: By callers that check the size of a received proof.</para>
    /// <para>Expected outcome: Thirty-two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Bytes = 32;

    /// <summary>Makes a proof.</summary>
    /// <remarks>
    /// <para>Purpose: Proves knowledge of the key without sending it.</para>
    /// <para>When to use: By the side that proves, and by the side that checks, which makes the proof again and compares.</para>
    /// <para>Expected outcome: Thirty-two bytes.</para>
    /// </remarks>
    /// <param name="kind">Whose proof it is, and of what.</param>
    /// <param name="key">The secret key, 32 bytes.</param>
    /// <param name="context">What the proof is about.</param>
    /// <param name="playerId">The ID of the player who rejoins, or null for none.</param>
    /// <exception cref="ArgumentException">The key is not 32 bytes.</exception>
    public static byte[] Create(ProofKind kind, byte[] key, ProofContext context, string? playerId)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (key is null || key.Length != Bytes)
        {
            throw new ArgumentException("The key of a proof is 32 bytes.", nameof(key));
        }

        using var buffer = new MemoryStream();
        Write(buffer, Encoding.UTF8.GetBytes(LabelOf(kind)));
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, context.ProtocolNumber);
        Write(buffer, number);
        Write(buffer, context.Fingerprint);
        Write(buffer, context.HostNonce);
        Write(buffer, context.ClientNonce);
        Write(buffer, context.Salt);
        Write(buffer, context.RunId);
        Write(buffer, playerId is null ? [] : Encoding.UTF8.GetBytes(playerId));
        return HMACSHA256.HashData(key, buffer.ToArray());
    }

    /// <summary>Compares a received proof with the one that was expected.</summary>
    /// <remarks>
    /// <para>Purpose: Compares in constant time, so the time taken tells nothing about how many bytes were right.</para>
    /// <para>When to use: Whenever a proof arrives.</para>
    /// <para>Expected outcome: True only when the proof is present, 32 bytes long and equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The proof that this side made.</param>
    /// <param name="received">The proof that arrived, or null.</param>
    public static bool Matches(byte[] expected, byte[]? received) =>
        received is { Length: Bytes } && CryptographicOperations.FixedTimeEquals(expected, received);

    /// <summary>Gives the label of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the four labels apart.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private static string LabelOf(ProofKind kind) => kind switch
    {
        ProofKind.ClientPassword => "agent-wars client password",
        ProofKind.HostPassword => "agent-wars host password",
        ProofKind.ClientToken => "agent-wars client token",
        ProofKind.HostToken => "agent-wars host token",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Writes a field with its length first.</summary>
    /// <remarks>
    /// <para>Purpose: Frames each field, so fields cannot run into each other.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Four bytes of length, then the field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="buffer">Where to write.</param>
    /// <param name="field">The field.</param>
    private static void Write(MemoryStream buffer, ReadOnlySpan<byte> field)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, field.Length);
        buffer.Write(length);
        buffer.Write(field);
    }
}
