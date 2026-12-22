namespace AgentWars.Presentation.Lobby;

/// <summary>What a seat of the lobby is.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the host's seat kinds, so that this project never needs the host's types.</para>
/// <para>When to use: In a <see cref="LobbySeatInput"/>.</para>
/// <para>Expected outcome: Human, AI or closed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LobbySeatKindInput
{
    /// <summary>A seat for a person.</summary>
    Human,

    /// <summary>A seat that an AI commander plays.</summary>
    Ai,

    /// <summary>A seat that is not used.</summary>
    Closed,
}
