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
    /// <remarks>
    /// <para>Purpose: Proves that the link works in this direction.</para>
    /// <para>When to use: Send it once, right after connecting.</para>
    /// <para>Expected outcome: The receiver logs the sender and shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ready,
}
