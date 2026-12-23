namespace AgentWars.Presentation.Playback;

/// <summary>How far the sight lines have drawn at one time of their stage.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sightCueFrameAt</c>, with its reduced-motion form. The lines draw in, hold, and fade, and a ring grows during the hold.</para>
/// <para>When to use: Each frame of the sight line stage, with the time since the stage began.</para>
/// <para>Expected outcome: An immutable value with every part in 0 to 1. <see cref="RingProgress"/> is null until the lines are drawn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Progress">How much of each line is drawn, from the spotter toward the target.</param>
/// <param name="Alpha">The multiplier of every opacity: 1 through the hold, then down to 0.</param>
/// <param name="RingProgress">How far the rings have grown, or null before they appear.</param>
public readonly record struct SightFrame(double Progress, double Alpha, double? RingProgress)
{
    /// <summary>How long the lines take to draw in, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>SIGHT_CUE_DRAW_IN_MS</c>.</para>
    /// <para>When to use: By <see cref="At"/>.</para>
    /// <para>Expected outcome: 300.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double DrawInMs = PlaybackPhase.StageMs / 5;

    /// <summary>How long the lines stay fully drawn, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>SIGHT_CUE_HOLD_MS</c>.</para>
    /// <para>When to use: By <see cref="At"/>.</para>
    /// <para>Expected outcome: 900.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double HoldMs = PlaybackPhase.StageMs * 3 / 5;

    /// <summary>How long the lines take to fade, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>SIGHT_CUE_FADE_MS</c>.</para>
    /// <para>When to use: By <see cref="At"/>.</para>
    /// <para>Expected outcome: 300.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double FadeMs = PlaybackPhase.StageMs / 5;

    /// <summary>Gives the frame at a time of the sight line stage.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the draw-in, hold and fade.</para>
    /// <para>When to use: Each frame of the stage.</para>
    /// <para>Expected outcome: A frame. A time before the stage counts as its start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stageMs">The time since the stage began.</param>
    /// <param name="reducedMotion">Whether motion is reduced: the finished lines and rings show during the hold and nothing shows outside it, and the stage keeps its length.</param>
    public static SightFrame At(double stageMs, bool reducedMotion = false)
    {
        double elapsed = Math.Max(0, stageMs);
        double holdEnd = DrawInMs + HoldMs;
        if (reducedMotion)
        {
            return elapsed >= DrawInMs && elapsed < holdEnd ? new SightFrame(1, 1, 1) : new SightFrame(0, 0, null);
        }

        double progress = Math.Min(1, elapsed / DrawInMs);
        double alpha = elapsed < holdEnd ? 1 : Math.Max(0, 1 - ((elapsed - holdEnd) / FadeMs));
        double? ring = elapsed < DrawInMs ? null : Math.Min(1, (elapsed - DrawInMs) / HoldMs);
        return new SightFrame(progress, alpha, ring);
    }
}
