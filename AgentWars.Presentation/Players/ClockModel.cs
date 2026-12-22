using System.Globalization;

namespace AgentWars.Presentation.Players;

/// <summary>Works out the clock pill.</summary>
/// <remarks>
/// <para>Purpose: Words the remaining time and decides when the clock is urgent, so the top bar and the banners agree.</para>
/// <para>When to use: Each time the host sends a clock, and once a second while it runs.</para>
/// <para>Expected outcome: A <see cref="ClockView"/>, or null when no clock runs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ClockModel
{
    /// <summary>The seconds left from which the clock is urgent.</summary>
    public const int UrgentSeconds = 15;

    /// <summary>Works out the pill.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the time format and the last 15 seconds.</para>
    /// <para>When to use: Whenever the pill is drawn.</para>
    /// <para>Expected outcome: The time rounded up to whole seconds, a fraction between 0 and 1, and urgent only while the clock runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="clock">The clock, or null when none runs.</param>
    public static ClockView? Of(ClockInput? clock)
    {
        if (clock is null)
        {
            return null;
        }

        long remaining = Math.Clamp(clock.RemainingMilliseconds, 0, Math.Max(0, clock.TotalMilliseconds));
        long seconds = (remaining + 999) / 1000;
        double fraction = clock.TotalMilliseconds <= 0 ? 0 : (double)remaining / clock.TotalMilliseconds;
        string label = LabelOf(clock.Kind);
        string text = string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
        bool urgent = clock.Running && seconds <= UrgentSeconds;
        return new ClockView(label, text, fraction, urgent, !clock.Running, TipOf(clock.Kind, clock.Running));
    }

    /// <summary>The label of a clock kind.</summary>
    /// <remarks>
    /// <para>Purpose: The pill says which clock it is.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Turn, Beat or Offer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static string LabelOf(ClockKindInput kind) => kind switch
    {
        ClockKindInput.Beat => "Beat",
        ClockKindInput.Offer => "Offer",
        _ => "Turn",
    };

    private static string TipOf(ClockKindInput kind, bool running)
    {
        string what = kind switch
        {
            ClockKindInput.Beat => "When it runs out, each party that is not ready commits the beat orders it has.",
            ClockKindInput.Offer => "When it runs out, the offer counts as Ignore.",
            _ => "When it runs out, every human side not marked Ready commits the orders it has. AI commanders keep their own consultation deadline.",
        };
        return running ? what : what + " The clock is stopped while the match waits.";
    }
}
