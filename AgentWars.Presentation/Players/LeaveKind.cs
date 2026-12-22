namespace AgentWars.Presentation.Players;

/// <summary>What leaving or quitting means for this client.</summary>
/// <remarks>
/// <para>Purpose: Picks the words of the question.</para>
/// <para>When to use: In <see cref="LeaveMatchText"/>.</para>
/// <para>Expected outcome: Solo, guest or host with guests.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LeaveKind
{
    /// <summary>A match with no network: it ends and cannot be opened again.</summary>
    Solo,

    /// <summary>A guest of another computer: the seat is kept.</summary>
    Guest,

    /// <summary>The host of a game that guests joined: the match ends for everyone.</summary>
    HostWithGuests,
}
