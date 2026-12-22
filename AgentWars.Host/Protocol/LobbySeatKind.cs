namespace AgentWars.Host.Protocol;

/// <summary>Who or what plays a seat of the lobby.</summary>
/// <remarks>
/// <para>Purpose: Names the three states of a lobby seat.</para>
/// <para>When to use: In a lobby seat row and in the request that changes a seat.</para>
/// <para>Expected outcome: Human seats wait for a player, AI seats get a commander, and closed seats are left out of the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LobbySeatKind
{
    /// <summary>A person plays the seat.</summary>
    Human,

    /// <summary>A commander of the host plays the seat.</summary>
    Ai,

    /// <summary>Nobody plays the seat and it is left out of the match.</summary>
    Closed,
}
