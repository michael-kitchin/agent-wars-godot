namespace HexToy.Logic;

/// <summary>Which part a copy of the toy plays in the two-copy exchange.</summary>
/// <remarks>
/// <para>Purpose: Names the three ways a copy can start, chosen on the command line.</para>
/// <para>When to use: Read from <see cref="LaunchOptions"/>, and sent as the sender of a <see cref="PeerMessage"/>.</para>
/// <para>Expected outcome: Written as its name in JSON, never as a number.</para>
/// </remarks>
public enum PeerRole
{
    /// <summary>Plays alone and opens no socket.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the toy run without a second copy.</para>
    /// <para>When to use: The default when no role is given.</para>
    /// <para>Expected outcome: The session shows that it plays alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Solo,

    /// <summary>Listens on the loopback address and accepts one peer.</summary>
    /// <remarks>
    /// <para>Purpose: Is the side that opens the port.</para>
    /// <para>When to use: Chosen with <c>--role=host</c>.</para>
    /// <para>Expected outcome: Waits until one peer connects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Host,

    /// <summary>Connects to a host on the loopback address.</summary>
    /// <remarks>
    /// <para>Purpose: Is the side that looks for a host.</para>
    /// <para>When to use: Chosen with <c>--role=join</c>.</para>
    /// <para>Expected outcome: Keeps trying until it connects or times out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Join,
}
