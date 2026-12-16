namespace AgentWars.Presentation.Playback;

/// <summary>The motion of a combat or loss mark: a pop-in, a short flash and a slow pulse.</summary>
/// <remarks>
/// <para>Purpose: Electron's lightning bolt and X are still pictures. Here they pop in, flash and then pulse. All values come from the seconds since the mark first showed, and are finite and never negative.</para>
/// <para>When to use: Each frame for each mark that shows.</para>
/// <para>Expected outcome: A scale that grows from 0 to 1.18 at 0.12 s, settles to 1.0 at 0.24 s and then pulses by 5 percent every 0.8 s, and a flash that falls from 0.9 to 0 by 0.25 s.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MarkMotion
{
    /// <summary>The seconds of the pop-in's rise.</summary>
    public const double PopSeconds = 0.12;

    /// <summary>The seconds at which the pop-in has settled.</summary>
    public const double SettleSeconds = 0.24;

    /// <summary>The seconds of one pulse after the pop-in.</summary>
    public const double PulseSeconds = 0.8;

    /// <summary>The seconds that the flash lasts.</summary>
    public const double FlashSeconds = 0.25;

    /// <summary>Gives the mark's scale.</summary>
    /// <remarks>
    /// <para>Purpose: Grows to 1.18 at 0.12 s with an ease-out, falls back to 1.0 at 0.24 s, then <c>1 + 0.05 sin(2 pi (t - 0.24) / 0.8)</c>.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A number from 0 up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The seconds since the mark first showed.</param>
    public static double Scale(double seconds)
    {
        double t = Math.Max(0.0, seconds);
        if (t < PopSeconds)
        {
            double through = t / PopSeconds;
            return 1.18 * (1.0 - Math.Pow(1.0 - through, 3.0));
        }

        if (t < SettleSeconds)
        {
            double through = (t - PopSeconds) / (SettleSeconds - PopSeconds);
            double smooth = through * through * (3.0 - (2.0 * through));
            return 1.18 - (0.18 * smooth);
        }

        return 1.0 + (0.05 * Math.Sin(2.0 * Math.PI * (t - SettleSeconds) / PulseSeconds));
    }

    /// <summary>Gives the opacity of the white flash behind the mark.</summary>
    /// <remarks>
    /// <para>Purpose: 0.9 at the start, falling linearly to 0 at 0.25 s, and 0 after.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A number from 0 to 0.9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The seconds since the mark first showed.</param>
    public static double FlashAlpha(double seconds) => 0.9 * (1.0 - Math.Clamp(Math.Max(0.0, seconds) / FlashSeconds, 0.0, 1.0));
}
