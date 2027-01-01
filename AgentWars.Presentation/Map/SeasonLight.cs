using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Map;

/// <summary>The tint that the date gives the map's light.</summary>
/// <remarks>
/// <para>Purpose: Makes the season visible: cool in January, fresh in April, bright and warm in July and amber in October, and in between on the days between. It is never dark, and it changes no rule: the weather has rules of its own.</para>
/// <para>When to use: <see cref="ShareFor"/> for the place in the year of a view, <see cref="At"/> for the tint at a latitude, <see cref="Toward"/> while the light changes and <see cref="Lit"/> for a light color under a tint.</para>
/// <para>Expected outcome: A tint of red, green and blue in linear light, with each channel near 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeasonLight
{
    /// <summary>The latitude, in degrees, beyond which a hemisphere has its own season in full.</summary>
    private const double BlendLatitude = 15.0;

    /// <summary>The days of a year, without a leap day.</summary>
    private const double YearDays = 365.0;

    /// <summary>How fast the tint follows its goal, which covers all but a hundredth of a change in about two seconds.</summary>
    private const double FadeRate = 2.3;

    /// <summary>The days before each month.</summary>
    private static readonly int[] DaysBefore = [0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334, 365];

    /// <summary>The northern tints of the middle of January, April, July and October, each with its place in the year.</summary>
    private static readonly (double Share, double R, double G, double B)[] Anchors =
    [
        (15.5 / YearDays, 0.90, 0.97, 1.10),
        (105.0 / YearDays, 0.98, 1.03, 0.97),
        (196.5 / YearDays, 1.06, 1.02, 0.92),
        (288.5 / YearDays, 1.10, 0.98, 0.84),
    ];

    /// <summary>The place in the year of a date.</summary>
    /// <remarks>
    /// <para>Purpose: One number for the season, from 0 at the start of January to 1 at the end of December.</para>
    /// <para>When to use: With a date of the game's calendar.</para>
    /// <para>Expected outcome: The middle of the day, or the middle of the month for a date with no day, as on the global map. A leap day counts as the last day of February.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="date">The date.</param>
    /// <returns>The share of the year.</returns>
    public static double YearShare(GameDate date)
    {
        int month = Math.Clamp(date.MonthIndex, 0, 11);
        int days = DaysBefore[month + 1] - DaysBefore[month];
        double middle = date.Day is { } day ? Math.Clamp(day, 1, days) - 0.5 : days / 2.0;
        return (DaysBefore[month] + middle) / YearDays;
    }

    /// <summary>The place in the year of a view's date, which is the date that the top bar shows.</summary>
    /// <remarks>
    /// <para>Purpose: The light and the date agree, also in a finished match, whose view is one turn ahead.</para>
    /// <para>When to use: With a map and the view that is drawn.</para>
    /// <para>Expected outcome: <see cref="YearShare"/> of the date of the last turn played.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> without a map or a view.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <returns>The share of the year.</returns>
    public static double ShareFor(GameMap map, MatchView view)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        return YearShare(GameCalendar.DateFor(map.Profile.Id, LastTurnPlayed.Of(view), view.Settings.Bonuses.StartMonth));
    }

    /// <summary>The tint at a place in the year and a latitude.</summary>
    /// <remarks>
    /// <para>Purpose: The south has the north's season of half a year later, and the two blend between 15 degrees south and north.</para>
    /// <para>When to use: With the latitude in the middle of the view.</para>
    /// <para>Expected outcome: A tint that changes smoothly with both numbers, also from December to January.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yearShare">The share of the year, of which only the part after the point counts.</param>
    /// <param name="latitude">The latitude in degrees.</param>
    /// <returns>The tint.</returns>
    public static (double R, double G, double B) At(double yearShare, double latitude)
    {
        (double nr, double ng, double nb) = North(yearShare);
        (double sr, double sg, double sb) = North(yearShare + 0.5);
        double north = Smooth((latitude + BlendLatitude) / (2.0 * BlendLatitude));
        return (Mix(sr, nr, north), Mix(sg, ng, north), Mix(sb, nb, north));
    }

    /// <summary>A tint some time later on its way to another.</summary>
    /// <remarks>
    /// <para>Purpose: A new turn changes the light over about two seconds, and not at once.</para>
    /// <para>When to use: Each frame while the light changes.</para>
    /// <para>Expected outcome: A tint between the two, closer to the goal the more time passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The tint now.</param>
    /// <param name="goal">The tint to reach.</param>
    /// <param name="seconds">The time that passed.</param>
    /// <returns>The tint.</returns>
    public static (double R, double G, double B) Toward((double R, double G, double B) from, (double R, double G, double B) goal, double seconds)
    {
        double part = 1.0 - Math.Exp(-FadeRate * Math.Max(0.0, seconds));
        return (Mix(from.R, goal.R, part), Mix(from.G, goal.G, part), Mix(from.B, goal.B, part));
    }

    /// <summary>A light's color under a tint, as a color with no channel over 1 and a factor for its energy.</summary>
    /// <remarks>
    /// <para>Purpose: A tint can raise a channel over 1, which a light color cannot hold.</para>
    /// <para>When to use: With a light color in linear light.</para>
    /// <para>Expected outcome: The product and a factor of 1, or, when a channel passes 1, the product divided by its largest channel and that channel as the factor. A tint of 1, 1, 1 gives the color as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="linear">The light's color.</param>
    /// <param name="tint">The tint.</param>
    /// <returns>The color and the factor.</returns>
    public static ((double R, double G, double B) Color, double Energy) Lit((double R, double G, double B) linear, (double R, double G, double B) tint)
    {
        (double r, double g, double b) = (linear.R * tint.R, linear.G * tint.G, linear.B * tint.B);
        double largest = Math.Max(r, Math.Max(g, b));
        return largest > 1.0 ? ((r / largest, g / largest, b / largest), largest) : ((r, g, b), 1.0);
    }

    /// <summary>The northern tint, eased between the two anchors around a place in the year.</summary>
    /// <param name="yearShare">The share of the year.</param>
    private static (double R, double G, double B) North(double yearShare)
    {
        double share = yearShare - Math.Floor(yearShare);
        int next = Array.FindIndex(Anchors, anchor => anchor.Share > share);
        (double Share, double R, double G, double B) to = Anchors[next < 0 ? 0 : next];
        (double Share, double R, double G, double B) from = Anchors[next <= 0 ? Anchors.Length - 1 : next - 1];
        double span = to.Share - from.Share + (to.Share <= from.Share ? 1.0 : 0.0);
        double past = share - from.Share + (share < from.Share ? 1.0 : 0.0);
        double part = Smooth(past / span);
        return (Mix(from.R, to.R, part), Mix(from.G, to.G, part), Mix(from.B, to.B, part));
    }

    /// <summary>The smoothstep of a share, held within 0 and 1.</summary>
    /// <param name="share">The share.</param>
    private static double Smooth(double share)
    {
        double held = Math.Clamp(share, 0.0, 1.0);
        return held * held * (3.0 - (2.0 * held));
    }

    /// <summary>The number a share of the way from one to another.</summary>
    /// <param name="from">One end.</param>
    /// <param name="to">The other end.</param>
    /// <param name="part">The share.</param>
    private static double Mix(double from, double to, double part) => from + ((to - from) * part);
}
