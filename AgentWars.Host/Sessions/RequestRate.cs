namespace AgentWars.Host.Sessions;

/// <summary>A token bucket that slows a client that sends faster than an honest one would.</summary>
/// <remarks>
/// <para>Purpose: Keeps one client from filling the session's loop with work. A client over the rate is not cut off. The host stops reading from it until a token is free.</para>
/// <para>When to use: One for each client that came over a socket, called by its read loop before each request. Clients of this process are exempt and have none.</para>
/// <para>Expected outcome: 40 requests a second, with a burst of 400, on the session's <see cref="TimeProvider"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RequestRate
{
    /// <summary>Tokens that come back each second.</summary>
    internal const double PerSecond = 40;

    /// <summary>The most tokens that can pile up, which is the largest burst.</summary>
    internal const double Burst = 400;

    /// <summary>The clock that the bucket refills on.</summary>
    private readonly TimeProvider _time;

    /// <summary>The tokens that are left as of <see cref="_stamp"/>.</summary>
    private double _tokens = Burst;

    /// <summary>The time when <see cref="_tokens"/> was counted.</summary>
    private long _stamp;

    /// <summary>Makes a full bucket.</summary>
    /// <remarks>
    /// <para>Purpose: A client starts with its whole burst.</para>
    /// <para>When to use: Once for each connection.</para>
    /// <para>Expected outcome: 400 tokens.</para>
    /// </remarks>
    /// <param name="time">The clock.</param>
    public RequestRate(TimeProvider time)
    {
        _time = time;
        _stamp = time.GetTimestamp();
    }

    /// <summary>Takes one token, waiting for it when there is none.</summary>
    /// <remarks>
    /// <para>Purpose: The slowing itself: a client over the rate waits here, and a client under it never does.</para>
    /// <para>When to use: By the read loop of a client, before it reads or hands on the next request.</para>
    /// <para>Expected outcome: Returns when a token was taken. The wait runs on the session's clock, so a test moves it by hand.</para>
    /// <para>Exceptions: An operation cancelled exception when the token was cancelled.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task WaitAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            TimeSpan wait = TryTake();
            if (wait <= TimeSpan.Zero)
            {
                return;
            }

            await Task.Delay(wait, _time, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Takes a token if one is free.</summary>
    /// <remarks>
    /// <para>Purpose: The arithmetic of the bucket, apart from the waiting.</para>
    /// <para>When to use: By <see cref="WaitAsync"/> and by tests.</para>
    /// <para>Expected outcome: Zero when a token was taken, or how long until the next one is free.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal TimeSpan TryTake()
    {
        long now = _time.GetTimestamp();
        _tokens = Math.Min(Burst, _tokens + _time.GetElapsedTime(_stamp, now).TotalSeconds * PerSecond);
        _stamp = now;
        if (_tokens >= 1)
        {
            _tokens -= 1;
            return TimeSpan.Zero;
        }

        return TimeSpan.FromSeconds((1 - _tokens) / PerSecond);
    }
}
