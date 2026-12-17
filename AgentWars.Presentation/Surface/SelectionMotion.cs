namespace AgentWars.Presentation.Surface;

/// <summary>The motion of the selection: the ring's pulse and the stack's lift.</summary>
/// <remarks>
/// <para>Purpose: Electron's selection ring is static. Here the gold ring pulses slowly and a selected stack lifts a little. These functions give the numbers apart from the engine.</para>
/// <para>When to use: Each frame while a ring shows or a lift moves.</para>
/// <para>Expected outcome: Finite values: the ring's alpha from 0.55 to 1.0 and its scale from 1.00 to 1.08 over a period of 1.6 seconds, and a lift from 0 to 0.6 world units in 0.15 seconds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SelectionMotion
{
    /// <summary>The seconds of one pulse.</summary>
    public const double PulseSeconds = 1.6;

    /// <summary>How far a selected stack lifts, in world units.</summary>
    public const double Lift = 0.6;

    /// <summary>The seconds that a lift or a drop takes.</summary>
    public const double LiftSeconds = 0.15;

    /// <summary>Gives the ring's opacity.</summary>
    /// <remarks>
    /// <para>Purpose: <c>0.775 + 0.225 sin(2 pi t / 1.6)</c>, so 0.55 to 1.0.</para>
    /// <para>When to use: Each frame while a ring shows.</para>
    /// <para>Expected outcome: A number from 0.55 to 1.0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The pulse clock, which every ring shares.</param>
    public static double RingAlpha(double seconds) => 0.775 + (0.225 * Math.Sin(2.0 * Math.PI * seconds / PulseSeconds));

    /// <summary>Gives the ring's scale.</summary>
    /// <remarks>
    /// <para>Purpose: <c>1.04 + 0.04 sin(2 pi t / 1.6)</c>, on the same clock as the opacity.</para>
    /// <para>When to use: Each frame while a ring shows.</para>
    /// <para>Expected outcome: A number from 1.00 to 1.08.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The pulse clock.</param>
    public static double RingScale(double seconds) => 1.04 + (0.04 * Math.Sin(2.0 * Math.PI * seconds / PulseSeconds));

    /// <summary>Gives the height of a stack's lift a time after its selection changed.</summary>
    /// <remarks>
    /// <para>Purpose: Moves from the height at the change to the new target with an ease-out cubic over 0.15 seconds. Because the start is the height at the change, a reversal in the middle is continuous and never overshoots.</para>
    /// <para>When to use: Each frame while a lift moves.</para>
    /// <para>Expected outcome: A height between the start and the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fromHeight">The height when the selection changed.</param>
    /// <param name="selected">Whether the stack is selected now.</param>
    /// <param name="sinceChange">The seconds since the change.</param>
    public static double LiftHeight(double fromHeight, bool selected, double sinceChange)
    {
        double progress = Math.Clamp(sinceChange / LiftSeconds, 0.0, 1.0);
        double eased = 1.0 - Math.Pow(1.0 - progress, 3.0);
        double target = selected ? Lift : 0.0;
        return fromHeight + ((target - fromHeight) * eased);
    }
}
