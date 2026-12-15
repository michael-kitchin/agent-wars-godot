namespace AgentWars.Presentation.Surface;

/// <summary>Turns the share of a glide's time into the share of its distance.</summary>
/// <remarks>
/// <para>Purpose: One place for the two easing curves, so they can be tested.</para>
/// <para>When to use: By <see cref="CameraGlide.At"/>.</para>
/// <para>Expected outcome: 0 at 0 and 1 at 1, rising in between and never past 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CameraEasing
{
    /// <summary>Applies an easing curve.</summary>
    /// <remarks>
    /// <para>Purpose: Ease-out is <c>1 - (1 - s)^3</c>. Ease-in-out is <c>4 s^3</c> up to one half, and <c>1 - (-2 s + 2)^3 / 2</c> after it.</para>
    /// <para>When to use: Each frame of a glide.</para>
    /// <para>Expected outcome: A value from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ease">The curve.</param>
    /// <param name="share">The share of the time that has passed, from 0 to 1.</param>
    public static double Apply(CameraEase ease, double share)
    {
        double s = Math.Min(Math.Max(share, 0.0), 1.0);
        if (ease == CameraEase.EaseOut)
        {
            double rest = 1.0 - s;
            return 1.0 - (rest * rest * rest);
        }

        if (s < 0.5)
        {
            return 4.0 * s * s * s;
        }

        double back = (-2.0 * s) + 2.0;
        return 1.0 - (back * back * back / 2.0);
    }
}
