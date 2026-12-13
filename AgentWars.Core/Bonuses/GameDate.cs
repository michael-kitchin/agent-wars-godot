namespace AgentWars.Core.Bonuses;

/// <summary>A date in the game's calendar.</summary>
/// <remarks>
/// <para>Purpose: Gives the weather lookup the month of a turn.</para>
/// <para>When to use: Made by <see cref="GameCalendar.DateFor"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Year">The game year, from 1.</param>
/// <param name="MonthIndex">The month from 0 for January to 11 for December.</param>
/// <param name="Day">The day of the month, or null on the global map, which counts months.</param>
public readonly record struct GameDate(int Year, int MonthIndex, int? Day);
