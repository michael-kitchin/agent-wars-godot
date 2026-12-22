namespace AgentWars.Presentation.Players;

/// <summary>A control of the Players tab's host area.</summary>
/// <remarks>
/// <para>Purpose: Names the buttons under Host controls.</para>
/// <para>When to use: In a <see cref="PlayersControl"/>.</para>
/// <para>Expected outcome: One value for each button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlayersControlKind
{
    /// <summary>Copies the address players join by.</summary>
    CopyJoinAddress,

    /// <summary>Saves the match, which the host does by itself.</summary>
    SaveMatch,

    /// <summary>Opens the host's door to players.</summary>
    OpenToPlayers,

    /// <summary>Closes the host's door.</summary>
    StopLettingIn,
}
