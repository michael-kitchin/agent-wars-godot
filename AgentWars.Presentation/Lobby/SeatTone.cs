namespace AgentWars.Presentation.Lobby;

/// <summary>How a seat's status is colored.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen pick green, amber or dim without knowing the words.</para>
/// <para>When to use: In a <see cref="LobbySeatRow"/>.</para>
/// <para>Expected outcome: One value for each family of status.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SeatTone
{
    /// <summary>Ready, shown in green.</summary>
    Ready,

    /// <summary>Waiting for the player, shown in amber.</summary>
    Waiting,

    /// <summary>Open or away, shown in the muted ink.</summary>
    Muted,
}
