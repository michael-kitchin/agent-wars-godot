namespace AgentWars.Presentation.Players;

/// <summary>What a banner's button does.</summary>
/// <remarks>
/// <para>Purpose: Names the one button a banner may have.</para>
/// <para>When to use: In a <see cref="Banner"/>.</para>
/// <para>Expected outcome: None, Leave match, Stop waiting or Watch.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BannerAction
{
    /// <summary>No button.</summary>
    None,

    /// <summary>Leave the match.</summary>
    LeaveMatch,

    /// <summary>Stop waiting for the players.</summary>
    StopWaiting,

    /// <summary>Open the question about a dropped player again.</summary>
    Answer,

    /// <summary>Open the battle to watch it.</summary>
    Watch,

    /// <summary>Open the Players tab of the console.</summary>
    ShowPlayers,
}
