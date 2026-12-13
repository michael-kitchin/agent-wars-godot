namespace AgentWars.Core.Bonuses;

/// <summary>One classified month of a hex's year.</summary>
/// <remarks>
/// <para>Purpose: A hot wet month shows as rain and still counts toward the heat tag, so both facts are kept.</para>
/// <para>When to use: As an element of the twelve months of a hex.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Display">The weather word of the month.</param>
/// <param name="CountsAsHeat">Whether the month counts toward the heat tag.</param>
public readonly record struct WeatherMonth(WeatherState Display, bool CountsAsHeat);
