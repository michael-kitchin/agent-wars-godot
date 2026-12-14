using System.Globalization;

namespace AgentWars.Core.Bonuses;

/// <summary>Writes a game date as the prompts show it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatGameDate</c> and <c>formatOrdinalLabel</c>: <c>November, Year 3</c> for a month, and <c>November 22nd, Year 1</c> for a day.</para>
/// <para>When to use: By the situation message, for the date after the turn number.</para>
/// <para>Expected outcome: English text with the invariant culture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GameDateLabel
{
    /// <summary>The English month names, January first.</summary>
    /// <remarks>
    /// <para>Purpose: Writes a month the same way on every machine, whatever the culture.</para>
    /// <para>When to use: Indexed by the date's zero-based month index.</para>
    /// <para>Expected outcome: Twelve names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] MonthNames = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    /// <summary>Writes the label of the date of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the date that <see cref="GameCalendar"/> finds for the turn.</para>
    /// <para>When to use: By the consultation prompt.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map's ID, which picks the calendar.</param>
    /// <param name="turn">The turn number.</param>
    /// <param name="startMonth">The month the match starts in, from 1.</param>
    public static string ForTurn(string mapId, int turn, int startMonth) => Of(GameCalendar.DateFor(mapId, turn, startMonth));

    /// <summary>Writes the label of a date.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's formatGameDate.</para>
    /// <para>When to use: By ForTurn.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="date">The date.</param>
    public static string Of(GameDate date)
    {
        string month = date.MonthIndex >= 0 && date.MonthIndex < MonthNames.Length ? MonthNames[date.MonthIndex] : MonthNames[0];
        string year = string.Create(CultureInfo.InvariantCulture, $"Year {date.Year}");
        return date.Day is { } day ? $"{month} {Ordinal(day)}, {year}" : $"{month}, {year}";
    }

    /// <summary>Writes a day with its English suffix.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's formatOrdinalLabel in the en-US locale.</para>
    /// <para>When to use: By Of.</para>
    /// <para>Expected outcome: Text such as <c>22nd</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The day.</param>
    private static string Ordinal(int value)
    {
        int normalized = Math.Max(1, value);
        int lastTwo = normalized % 100;
        string suffix = lastTwo is >= 11 and <= 13 ? "th" : (normalized % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return normalized.ToString("N0", CultureInfo.InvariantCulture) + suffix;
    }
}
