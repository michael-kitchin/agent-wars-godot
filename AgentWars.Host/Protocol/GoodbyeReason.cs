namespace AgentWars.Host.Protocol;

/// <summary>Why the host ends a connection on purpose.</summary>
/// <remarks>
/// <para>Purpose: A client that is told why a connection ended can say so, and knows whether trying again can help. Every end that the host chooses has one of these reasons.</para>
/// <para>When to use: In a <see cref="Goodbye"/>, which is the last message of a connection.</para>
/// <para>Expected outcome: One value. A client does not reconnect after any of them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum GoodbyeReason
{
    /// <summary>The player who hosts the match left it.</summary>
    HostLeft,

    /// <summary>The match is over and its last messages are out.</summary>
    MatchOver,

    /// <summary>The host took the seat from this player.</summary>
    Removed,

    /// <summary>The same player connected again, and this older connection is no longer needed.</summary>
    Replaced,

    /// <summary>The host program is stopping, or the session ended before the match did.</summary>
    HostStopped,

    /// <summary>The player held no seat for two minutes in a running match, so the host let the connection go. The player may sign in again when a seat is open.</summary>
    NoSeat,

    /// <summary>An error on the host ended the match. The host's log has the details.</summary>
    HostFailed,
}
