namespace AgentWars.Presentation.Lobby;

/// <summary>Whether the player of a seat is there.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the host's presence values.</para>
/// <para>When to use: In a <see cref="LobbySeatInput"/>.</para>
/// <para>Expected outcome: Connected, away or open (no player).</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LobbyPresenceInput
{
    /// <summary>The player is connected.</summary>
    Connected,

    /// <summary>The player dropped and the seat is kept for them.</summary>
    Away,

    /// <summary>Nobody holds the seat.</summary>
    Open,
}
