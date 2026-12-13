namespace AgentWars.Core.ModelCalls;

/// <summary>The time limits of one model call.</summary>
/// <remarks>
/// <para>Purpose: Holds the reference's limits, and lets a test shorten them.</para>
/// <para>When to use: Pass the defaults, or a shorter set in tests.</para>
/// <para>Expected outcome: Request 180 s, reply idle 15 s, reply total 180 s, and a retry delay of 300 ms plus 0 to 699 ms.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ModelCallTimings
{
    /// <summary>The limit for a whole attempt, the body included. Missing it is a timeout.</summary>
    public TimeSpan Request { get; init; } = TimeSpan.FromSeconds(180);

    /// <summary>How long the body may go without a piece. Missing it is a stall.</summary>
    public TimeSpan ReplyIdle { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>How long the body may take from the headers on. Missing it is a stall.</summary>
    public TimeSpan ReplyTotal { get; init; } = TimeSpan.FromSeconds(180);

    /// <summary>Gives the pause before a retry.</summary>
    public Func<TimeSpan> RetryDelay { get; init; } = DefaultRetryDelay;

    /// <summary>Gives 300 ms plus 0 to 699 ms.</summary>
    /// <remarks>
    /// <para>Purpose: Spreads retries. The random part may use <see cref="Random.Shared"/>, because it decides no game outcome.</para>
    /// <para>When to use: As the default of <see cref="RetryDelay"/>.</para>
    /// <para>Expected outcome: A span from 300 to 999 ms.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TimeSpan DefaultRetryDelay() => TimeSpan.FromMilliseconds(300 + Random.Shared.Next(0, 700));
}
