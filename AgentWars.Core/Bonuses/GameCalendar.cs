using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Bonuses;

/// <summary>Turns a turn number into a date, as the reference's calendar does.</summary>
/// <remarks>
/// <para>Purpose: Picks the month whose weather applies to a turn.</para>
/// <para>When to use: By the weather rules.</para>
/// <para>Expected outcome: The global map moves one month a turn, every other map one week.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GameCalendar
{
    /// <summary>The length of each month in a common year.</summary>
    /// <remarks>
    /// <para>Purpose: The weekly calendar carries days over month ends.</para>
    /// <para>When to use: By <see cref="DaysInMonth"/>.</para>
    /// <para>Expected outcome: Twelve numbers from January to December.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly int[] CommonYear = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    /// <summary>Finds the date of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the month index that the weather pack is read at.</para>
    /// <para>When to use: Once for a turn, not once for each hex.</para>
    /// <para>Expected outcome: A monthly date on the global map, and a weekly one elsewhere. A turn below 1 counts as 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map's ID.</param>
    /// <param name="turn">The turn number, from 1.</param>
    /// <param name="startMonth">The month of turn 1, from 1 to 12.</param>
    public static GameDate DateFor(string mapId, int turn, int startMonth)
    {
        GameLog.Trace("Finding the date of turn {0} on {1}", turn, mapId);
        int number = Math.Max(1, turn);
        int start = startMonth is >= 1 and <= 12 ? startMonth : 1;
        return string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal)
            ? new GameDate((number - 1) / 12 + 1, (number - 1 + start - 1) % 12, null)
            : Weekly(number, start);
    }

    /// <summary>Walks a weekly calendar from day 1 of the start month.</summary>
    /// <remarks>
    /// <para>Purpose: Adds seven days a turn and carries over the end of each month.</para>
    /// <para>When to use: By <see cref="DateFor"/>.</para>
    /// <para>Expected outcome: The year goes up after 12 months have elapsed, not in January.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn number, from 1.</param>
    /// <param name="start">The start month, from 1 to 12.</param>
    private static GameDate Weekly(int turn, int start)
    {
        int year = 1;
        int month = start - 1;
        int day = 1;
        int elapsed = 0;
        for (int step = 1; step < turn; step++)
        {
            day += 7;
            while (day > DaysInMonth(year, month))
            {
                day -= DaysInMonth(year, month);
                elapsed++;
                year = elapsed / 12 + 1;
                month = (start - 1 + elapsed) % 12;
            }
        }

        return new GameDate(year, month, day);
    }

    /// <summary>Counts the days of a month.</summary>
    /// <remarks>
    /// <para>Purpose: Year 1 is a leap year, and so is every fourth year after it.</para>
    /// <para>When to use: By <see cref="Weekly"/>.</para>
    /// <para>Expected outcome: 29 for February of a leap year, and the common length otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="year">The game year.</param>
    /// <param name="month">The month index from 0.</param>
    private static int DaysInMonth(int year, int month) => month == 1 && (year - 1) % 4 == 0 ? 29 : CommonYear[month];
}
