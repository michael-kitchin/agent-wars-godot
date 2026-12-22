namespace AgentWars.Presentation.Players;

/// <summary>Which clock is running.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the host's clock kinds.</para>
/// <para>When to use: In a <see cref="ClockInput"/>.</para>
/// <para>Expected outcome: Turn, beat or offer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ClockKindInput
{
    /// <summary>The turn's planning clock.</summary>
    Turn,

    /// <summary>A battle beat's clock.</summary>
    Beat,

    /// <summary>The clock of a battle offer.</summary>
    Offer,
}
