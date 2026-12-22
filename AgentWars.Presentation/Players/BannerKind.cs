namespace AgentWars.Presentation.Players;

/// <summary>What a banner is about.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen pick an icon and decide what is filed in Reports.</para>
/// <para>When to use: In a <see cref="Banner"/>.</para>
/// <para>Expected outcome: One value for each banner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BannerKind
{
    /// <summary>This client lost the host and is reconnecting.</summary>
    Connection,

    /// <summary>The connection ended.</summary>
    Ended,

    /// <summary>The match was paused while nobody was connected.</summary>
    PausedAfterEmpty,

    /// <summary>The match waits for players to come back.</summary>
    WaitingForPlayer,

    /// <summary>A loaded match waits for human seats that nobody has taken, and the host could hand them to an AI commander.</summary>
    WaitingForLoadedSeats,

    /// <summary>The host is deciding what to do about a dropped player.</summary>
    HostDeciding,

    /// <summary>The match waits for this client to answer for a dropped player.</summary>
    AnswerNeeded,

    /// <summary>A player lost connection and their side plays standing orders.</summary>
    PlayerDropped,

    /// <summary>A clock is almost out.</summary>
    ClockLow,

    /// <summary>Another player is fighting a battle.</summary>
    Battle,
}
