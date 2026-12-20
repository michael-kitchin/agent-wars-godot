namespace AgentWars.Presentation.Players;

/// <summary>Whether a seat is played by a person or an AI commander.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy, so that the Players tab never needs the rules' seat kinds.</para>
/// <para>When to use: In a <see cref="PlayerRowInput"/>.</para>
/// <para>Expected outcome: Human or AI.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlayerKindInput
{
    /// <summary>A person plays, or a stand-in plays for one.</summary>
    Human,

    /// <summary>An AI commander plays.</summary>
    Ai,
}
