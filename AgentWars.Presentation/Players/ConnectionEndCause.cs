namespace AgentWars.Presentation.Players;

/// <summary>Why a joined player's connection ended for good.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the host's goodbye reasons and of the two ways a connection ends with none, so that every end has a sentence and a way out.</para>
/// <para>When to use: In a <see cref="BannerConnection"/> and for <see cref="ConnectionEndText"/>.</para>
/// <para>Expected outcome: One value for each reason that the client can learn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConnectionEndCause
{
    /// <summary>The player who hosts closed the game.</summary>
    HostLeft,

    /// <summary>The match finished by its own rules and the host let the connection go.</summary>
    MatchOver,

    /// <summary>The host removed the player, or released the seat.</summary>
    Removed,

    /// <summary>The same player signed in from another computer.</summary>
    Replaced,

    /// <summary>The dedicated host program stopped.</summary>
    HostStopped,

    /// <summary>The host let a client with no seat go.</summary>
    NoSeat,

    /// <summary>An error on the host ended the match.</summary>
    HostFailed,

    /// <summary>Every attempt to come back failed.</summary>
    GaveUp,

    /// <summary>The connection closed with no goodbye and no attempt was left.</summary>
    Lost,
}
