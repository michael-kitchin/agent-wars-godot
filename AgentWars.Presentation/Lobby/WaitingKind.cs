namespace AgentWars.Presentation.Lobby;

/// <summary>What a lobby waits for before the match can start.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the host's start reasons, so that this project never needs the host's types. A thin adapter in the client copies one into the other.</para>
/// <para>When to use: In a <see cref="LobbyWaitInput"/>.</para>
/// <para>Expected outcome: One value for each reason that the host can send.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum WaitingKind
{
    /// <summary>A human seat has no player.</summary>
    SeatEmpty,

    /// <summary>The player who holds a seat is away.</summary>
    PlayerAway,

    /// <summary>The player who holds a seat has not picked a home.</summary>
    NeedsHome,

    /// <summary>Fewer than two sides would play.</summary>
    NeedsTwoSides,
}
