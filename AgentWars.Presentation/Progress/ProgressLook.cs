namespace AgentWars.Presentation.Progress;

/// <summary>What the work indicator draws.</summary>
/// <remarks>
/// <para>Purpose: Names the four looks that the shared bar and spinner can have.</para>
/// <para>When to use: Read from <see cref="ProgressLook.Kind"/>.</para>
/// <para>Expected outcome: One of the four.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ProgressKind
{
    /// <summary>Nothing shows yet.</summary>
    Hidden,

    /// <summary>A turning ring.</summary>
    Spinner,

    /// <summary>A bar filled to a fraction.</summary>
    Bar,

    /// <summary>A bar with a flowing stripe, for work that cannot be measured or has stalled.</summary>
    Indeterminate,
}

/// <summary>The decision of what to show for a piece of machine work.</summary>
/// <remarks>
/// <para>Purpose: One rule for every bar and spinner of the client: nothing for quick work, a spinner for short work, a bar for long work that can be measured, and a flowing bar when it cannot be measured or has stalled.</para>
/// <para>When to use: Each frame, by the Godot bar and spinner.</para>
/// <para>Expected outcome: A look with the fraction of a bar. The clock is passed in, so tests need no waiting.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What to draw.</param>
/// <param name="Fraction">The fraction of a <see cref="ProgressKind.Bar"/>, else 0.</param>
public readonly record struct ProgressLook(ProgressKind Kind, double Fraction)
{
    /// <summary>The time without an advance after which a bar is taken to have stalled.</summary>
    public static readonly TimeSpan StallAfter = TimeSpan.FromSeconds(5);

    /// <summary>The time after which quick work gets an indicator.</summary>
    public static readonly TimeSpan DefaultShowAfter = TimeSpan.FromSeconds(2);

    /// <summary>Decides the look.</summary>
    /// <remarks>
    /// <para>Purpose: The single place for the 2 second, 10 second and 5 second rules.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Hidden before <paramref name="showAfter"/>. A spinner for short work. For long work a bar when a fraction is known and grew within the last 5 seconds, else an indeterminate bar.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for null progress.</para>
    /// </remarks>
    /// <param name="progress">What the work reports.</param>
    /// <param name="now">The moment now.</param>
    /// <param name="elapsed">The time since the work started.</param>
    /// <param name="showAfter">The time before which nothing shows.</param>
    public static ProgressLook Of(WorkProgress progress, DateTimeOffset now, TimeSpan elapsed, TimeSpan showAfter)
    {
        ArgumentNullException.ThrowIfNull(progress);
        if (elapsed < showAfter)
        {
            return new ProgressLook(ProgressKind.Hidden, 0.0);
        }

        if (progress.Length == WorkLength.Brief)
        {
            return new ProgressLook(ProgressKind.Spinner, 0.0);
        }

        if (progress.Fraction is { } fraction && !double.IsNaN(fraction) && now - progress.LastAdvance < StallAfter)
        {
            return new ProgressLook(ProgressKind.Bar, Math.Clamp(fraction, 0.0, 1.0));
        }

        return new ProgressLook(ProgressKind.Indeterminate, 0.0);
    }
}
