namespace AgentWars.Core.Bonuses;

/// <summary>The weather of one month on a strategic hex.</summary>
/// <remarks>
/// <para>Purpose: The four words the calendar, the penalties and the acclimation tags accept.</para>
/// <para>When to use: As the display state of a hex and as a unit's tag.</para>
/// <para>Expected outcome: <see cref="Mild"/> is the baseline and never a tag.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum WeatherState
{
    /// <summary>No effect.</summary>
    Mild = 0,

    /// <summary>Wet weather.</summary>
    Rain = 1,

    /// <summary>Snow.</summary>
    Snow = 2,

    /// <summary>Heat.</summary>
    Heat = 3,
}
