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
    public required PeerMessageKind Kind { get; init; }

    /// <summary>The role of the copy that sent it.</summary>
    public required PeerRole Sender { get; init; }
}
