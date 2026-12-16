namespace AgentWars.Presentation.Playback;

/// <summary>The curves of a lost coin: a white flash, then a shrink and a sink that fade it out.</summary>
/// <remarks>
/// <para>Purpose: Gives every number apart from the engine. All curves take the wreck's progress from 0 to 1 over <see cref="Seconds"/>, and each moves one way only.</para>
/// <para>When to use: Each frame for each wreck.</para>
/// <para>Expected outcome: Finite values: the flash's white share from 0.7 to 0 by progress 0.17, the scale from 1 to 0.15, the sink from 0 to 1.6 world units and the opacity from 1 to 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WreckMotion
{
    /// <summary>The seconds that a wreck plays.</summary>
    public const double Seconds = 0.7;

    /// <summary>The progress at which the flash ends and the shrink and the sink begin.</summary>
    public const double FlashEnd = 0.17;

    /// <summary>The progress at which the fade begins.</summary>
    public const double FadeStart = 0.64;

    /// <summary>How far the coin sinks, in world units.</summary>
    public const double SinkDepth = 1.6;

    /// <summary>The smallest scale.</summary>
    public const double SmallestScale = 0.15;

    /// <summary>Gives the share of white mixed into the coin's body.</summary>
    /// <remarks>
    /// <para>Purpose: 0.7 at the start, falling linearly to 0 at progress 0.17.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A number from 0 to 0.7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="progress">The wreck's progress.</param>
    public static double FlashMix(double progress) => 0.7 * (1.0 - Math.Clamp(progress / FlashEnd, 0.0, 1.0));

    /// <summary>Gives the coin's scale.</summary>
    /// <remarks>
    /// <para>Purpose: 1 until the flash ends, then easing in to 0.15 at the end.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A number from 0.15 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="progress">The wreck's progress.</param>
    public static double Scale(double progress) => 1.0 - ((1.0 - SmallestScale) * EaseIn(progress));

    /// <summary>Gives how far the coin has sunk.</summary>
    /// <remarks>
    /// <para>Purpose: 0 until the flash ends, then easing in to 1.6 world units.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A number from 0 to 1.6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="progress">The wreck's progress.</param>
    public static double Sink(double progress) => SinkDepth * EaseIn(progress);

    /// <summary>Gives the coin's opacity.</summary>
    /// <remarks>
    /// <para>Purpose: 1 until 0.64, then linear to 0 at the end.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A number from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="progress">The wreck's progress.</param>
    public static double Alpha(double progress) => 1.0 - Math.Clamp((progress - FadeStart) / (1.0 - FadeStart), 0.0, 1.0);

    /// <summary>Tells whether the burst of particles starts in this frame.</summary>
    /// <remarks>
    /// <para>Purpose: The burst starts when the wreck starts, at progress 0. It fires once, even when a frame comes late and the wreck is first seen after its start.</para>
    /// <para>When to use: Each frame for each wreck.</para>
    /// <para>Expected outcome: True when the wreck was not shown in the previous frame, or when its start lies in the step from the previous progress to this one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The wreck's progress in the previous frame, or null when it was not shown.</param>
    /// <param name="now">The wreck's progress now.</param>
    public static bool BurstStarts(double? previous, double now) => previous is null || (previous < 0.0 && now >= 0.0);

    /// <summary>Eases in from the end of the flash.</summary>
    /// <remarks>
    /// <para>Purpose: Zero until <see cref="FlashEnd"/>, then the square of the way to the end.</para>
    /// <para>When to use: By the curves above.</para>
    /// <para>Expected outcome: A number from 0 to 1 that never falls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="progress">The wreck's progress.</param>
    private static double EaseIn(double progress)
    {
        double through = Math.Clamp((progress - FlashEnd) / (1.0 - FlashEnd), 0.0, 1.0);
        return through * through;
    }
}
