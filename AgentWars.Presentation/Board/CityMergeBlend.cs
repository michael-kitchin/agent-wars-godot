namespace AgentWars.Presentation.Board;

/// <summary>The change from one merge step to the next over a short time.</summary>
/// <remarks>
/// <para>Purpose: A change of step must not be a sudden swap, so the step that leaves and the step that arrives are both shown for a moment.</para>
/// <para>When to use: One for each strategic map scene, advanced each frame.</para>
/// <para>Expected outcome: At rest, one step in full. During a change, two steps whose presences add up to 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityMergeBlend
{
    /// <summary>The seconds that a change takes.</summary>
    public const double Seconds = 0.25;

    /// <summary>The seconds that a change takes with reduced motion.</summary>
    public const double ReducedSeconds = 0.15;

    /// <summary>The most that one call counts, so that a slow frame never makes a change a sudden swap.</summary>
    public const double MostSecondsPerCall = 0.1;

    /// <summary>Whether a step has been asked for yet.</summary>
    private bool _started;

    /// <summary>Gets the step that is arriving, or that shows at rest.</summary>
    public int Shown { get; private set; } = 1;

    /// <summary>Gets the step that is leaving, or null at rest.</summary>
    public int? Leaving { get; private set; }

    /// <summary>Gets how far the change has gone, from 0 to 1, and 1 at rest.</summary>
    public double Progress { get; private set; } = 1.0;

    /// <summary>Moves the blend toward a wanted step.</summary>
    /// <remarks>
    /// <para>Purpose: The first call shows its step at once. A step wanted during a change waits until the change ends, and then the blend goes straight to the newest one.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The properties of the new moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The step that the view asks for.</param>
    /// <param name="seconds">The time since the last call.</param>
    /// <param name="reduced">Whether motion is reduced.</param>
    public void Advance(int wanted, double seconds, bool reduced)
    {
        if (!_started)
        {
            _started = true;
            Shown = wanted;
            return;
        }

        if (Leaving is not null)
        {
            Progress += Math.Clamp(seconds, 0.0, MostSecondsPerCall) / (reduced ? ReducedSeconds : Seconds);
            if (Progress >= 1.0)
            {
                Progress = 1.0;
                Leaving = null;
            }
        }
        else if (wanted != Shown)
        {
            Leaving = Shown;
            Shown = wanted;
            Progress = 0.0;
        }
    }

    /// <summary>Gives how much of a step shows.</summary>
    /// <remarks>
    /// <para>Purpose: Both steps of a change are drawn, each partly.</para>
    /// <para>When to use: By the layers that draw a step.</para>
    /// <para>Expected outcome: A share from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <returns><see cref="Progress"/> for the shown step, the rest of it for the leaving one and 0 for the others.</returns>
    public double PresenceOf(int step) => step == Shown ? Progress : step == Leaving ? 1.0 - Progress : 0.0;
}
