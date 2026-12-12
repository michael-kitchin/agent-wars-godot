namespace HexToy.Logic;

/// <summary>The kinds of message the two copies exchange.</summary>
/// <remarks>
/// <para>Purpose: Names what a <see cref="PeerMessage"/> means.</para>
/// <para>When to use: Set it on every message; add a member for each new kind.</para>
/// <para>Expected outcome: Written as its name in JSON, never as a number.</para>
/// </remarks>
public enum PeerMessageKind
{
    /// <summary>The sender is connected and ready.</summary>
    Ready,
}
