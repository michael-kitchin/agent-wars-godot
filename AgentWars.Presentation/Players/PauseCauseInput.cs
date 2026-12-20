namespace AgentWars.Presentation.Players;

/// <summary>Why the match is paused.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the host's pause causes.</para>
/// <para>When to use: In a <see cref="BannerPause"/>.</para>
/// <para>Expected outcome: None, waiting for seats, or nobody connected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PauseCauseInput
{
    /// <summary>Not paused.</summary>
    None,

    /// <summary>Waiting for named players to come back.</summary>
    WaitingForSeats,

    /// <summary>No human was connected.</summary>
    NobodyConnected,
}
