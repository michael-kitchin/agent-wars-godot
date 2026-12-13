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
    /// <remarks>
    /// <para>Purpose: Same as the reference's abort timer, which covers the wait for headers and the body.</para>
    /// <para>When to use: Shorten it only in tests.</para>
    /// <para>Expected outcome: 180 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan Request { get; init; } = TimeSpan.FromSeconds(180);

    /// <summary>How long the body may go without a piece. Missing it is a stall.</summary>
    /// <remarks>
    /// <para>Purpose: Same as the reference's idle limit. It notices a dead connection long before the request limit.</para>
    /// <para>When to use: Shorten it only in tests.</para>
    /// <para>Expected outcome: 15 seconds, counted again from each piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan ReplyIdle { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>How long the body may take from the headers on. Missing it is a stall.</summary>
    /// <remarks>
    /// <para>Purpose: Same as the reference's hard limit. With the default values the request limit always ends first.</para>
    /// <para>When to use: Shorten it only in tests.</para>
    /// <para>Expected outcome: 180 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan ReplyTotal { get; init; } = TimeSpan.FromSeconds(180);

    /// <summary>Gives the pause before a retry.</summary>
    /// <remarks>
    /// <para>Purpose: A short random pause keeps seats that failed together from retrying together.</para>
    /// <para>When to use: Replace it in tests with a fixed pause.</para>
    /// <para>Expected outcome: Called once before each retry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
