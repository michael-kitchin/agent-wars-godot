namespace HexToy.Logic;

/// <summary>One message between the two copies of the toy.</summary>
/// <remarks>
/// <para>Purpose: Carries what happened and who said it. Both fields are <c>required</c>, so a line that lacks one is rejected when it is decoded.</para>
/// <para>When to use: Build it to send, and read it after <see cref="PeerMessageCodec.Decode"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// </remarks>
public sealed record PeerMessage
{
    /// <summary>What the message means.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the receiver how to react.</para>
    /// <para>When to use: Set it on every message.</para>
    /// <para>Expected outcome: A known kind, because decoding rejects unknown names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PeerMessageKind Kind { get; init; }

    /// <summary>The role of the copy that sent it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the receiver name the other copy.</para>
    /// <para>When to use: Set it to the sending copy's own role.</para>
    /// <para>Expected outcome: A known role, because decoding rejects unknown names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PeerRole Sender { get; init; }
}
