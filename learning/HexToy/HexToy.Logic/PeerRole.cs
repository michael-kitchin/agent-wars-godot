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
    Solo,

    /// <summary>Listens on the loopback address and accepts one peer.</summary>
    Host,

    /// <summary>Connects to a host on the loopback address.</summary>
    Join,
}
