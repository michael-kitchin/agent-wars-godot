using System.Globalization;

namespace AgentWars.Presentation.Panels;

/// <summary>The small text formats of the standings.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>cityHexPhrase</c>, <c>consultationPhrase</c>, <c>formatThinkTimeLabel</c> and <c>formatMatchCost</c> of the reference.</para>
/// <para>When to use: By the standings and the result line.</para>
/// <para>Expected outcome: Invariant-culture text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StandingTexts
{
    /// <summary>The label beside the match total.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's words.</para>
    /// <para>When to use: At the left of the total line.</para>
    /// <para>Expected outcome: "Model cost this match".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TotalLabel = "Model cost this match";

    /// <summary>Writes a city hex count.</summary>
    /// <remarks>
    /// <para>Purpose: A singular for one.</para>
    /// <para>When to use: In a status and in the shared-first sentence.</para>
    /// <para>Expected outcome: "1 city hex" or "N city hexes".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count.</param>
    public static string CityHexes(int count) => count == 1 ? "1 city hex" : string.Create(CultureInfo.InvariantCulture, $"{count} city hexes");

    /// <summary>Writes a consultation count.</summary>
    /// <remarks>
    /// <para>Purpose: A singular for one.</para>
    /// <para>When to use: In a commander line.</para>
    /// <para>Expected outcome: "1 consultation" or "N consultations".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count.</param>
    public static string Consultations(int count) => count == 1 ? "1 consultation" : string.Create(CultureInfo.InvariantCulture, $"{count} consultations");

    /// <summary>Writes the time a model spent thinking.</summary>
    /// <remarks>
    /// <para>Purpose: "m:ss thinking" under an hour and "h:mm:ss thinking" from an hour, with the seconds floored. The hours are never cast, so an absurd time cannot overflow.</para>
    /// <para>When to use: In a commander line.</para>
    /// <para>Expected outcome: The label. A negative time reads "0:00 thinking".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="time">The time.</param>
    public static string ThinkTime(TimeSpan time)
    {
        if (time < TimeSpan.Zero)
        {
            return "0:00 thinking";
        }

        double totalSeconds = Math.Floor(time.TotalSeconds);
        double hours = Math.Floor(totalSeconds / 3600);
        double minutes = Math.Floor(totalSeconds % 3600 / 60);
        string seconds = (totalSeconds % 60).ToString("00", CultureInfo.InvariantCulture);
        return hours < 1
            ? string.Create(CultureInfo.InvariantCulture, $"{minutes:F0}:{seconds} thinking")
            : string.Create(CultureInfo.InvariantCulture, $"{hours:F0}:{minutes:00}:{seconds} thinking");
    }

    /// <summary>Writes a cost in dollars.</summary>
    /// <remarks>
    /// <para>Purpose: Rounds to cents with halves away from zero, as the reference's rounding does for a cost that is not negative.</para>
    /// <para>When to use: For each seat's cost and for the total.</para>
    /// <para>Expected outcome: "$1.92". A value that is not finite reads "$0.00". Nothing is cast to an integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dollars">The cost.</param>
    public static string Dollars(double dollars)
    {
        double cents = Math.Round((double.IsFinite(dollars) ? dollars : 0) * 100, MidpointRounding.AwayFromZero);
        string sign = cents < 0 ? "-" : string.Empty;
        double abs = Math.Abs(cents);
        return string.Create(CultureInfo.InvariantCulture, $"{sign}${Math.Floor(abs / 100):F0}.{abs % 100:00}");
    }
}
