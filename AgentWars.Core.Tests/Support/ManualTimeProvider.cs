namespace AgentWars.Core.Tests.Support;

/// <summary>A clock whose time and timers move only when a test says so.</summary>
/// <remarks>
/// <para>Purpose: <see cref="SettableTimeProvider"/> and <see cref="StepClock"/> answer what time it is, but their timers run on the real clock. A time limit that a test must reach needs timers that fire when the test advances the clock.</para>
/// <para>When to use: In a test of a time limit, which passes it to code that makes a cancellation source or a timer from the provider.</para>
/// <para>Expected outcome: A timer fires, on the thread that calls <see cref="Advance"/>, once the clock has moved to or past its due time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ManualTimeProvider : TimeProvider
{
    /// <summary>The timers that are waiting.</summary>
    private readonly List<ManualTimer> _timers = [];

    /// <summary>The time that has passed since the clock was made.</summary>
    private TimeSpan _elapsed;

    /// <summary>Answers the clock's time.</summary>
    /// <remarks>
    /// <para>Purpose: A fixed start plus what the test has advanced.</para>
    /// <para>When to use: By code that reads the time.</para>
    /// <para>Expected outcome: The start time plus the elapsed time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override DateTimeOffset GetUtcNow() => new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero) + _elapsed;

    /// <summary>Answers the clock's timestamp.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="TimeProvider.GetElapsedTime(long)"/> measure what the test advanced.</para>
    /// <para>When to use: By code that measures a duration.</para>
    /// <para>Expected outcome: Ticks of the elapsed time, at the frequency of this clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override long GetTimestamp() => _elapsed.Ticks;

    /// <summary>Gives the frequency of the timestamp.</summary>
    /// <remarks>
    /// <para>Purpose: One tick of a timestamp is one tick of a time span.</para>
    /// <para>When to use: By code that converts a timestamp.</para>
    /// <para>Expected outcome: Ten million.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>The number of timers that wait for the clock.</summary>
    /// <remarks>
    /// <para>Purpose: A limit that starts on another thread starts later than the test can see. A clock advanced before that never reaches it.</para>
    /// <para>When to use: In a test that waits for a limit to start before it advances the clock.</para>
    /// <para>Expected outcome: Timers that have fired or were disposed are not counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int WaitingTimers
    {
        get
        {
            lock (_timers)
            {
                return _timers.Count;
            }
        }
    }

    /// <summary>Counts the waiting timers that fire once the clock moves on by a span.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a short limit from a long one that waits at the same time, so a test advances the clock only once the limit it means has started.</para>
    /// <para>When to use: In a test that waits for one limit among several before it advances the clock.</para>
    /// <para>Expected outcome: The number of waiting timers due at or before the current time plus the span.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">How far the clock would move.</param>
    public int TimersDueWithin(TimeSpan span)
    {
        lock (_timers)
        {
            return _timers.Count(timer => timer.Due <= _elapsed + span);
        }
    }

    /// <summary>Makes a timer that fires when the clock is advanced.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the real timer of the base class.</para>
    /// <para>When to use: By code that makes a timer or a cancellation source that ends after a time.</para>
    /// <para>Expected outcome: A timer due at the given time after now. A period is ignored, and the timer fires once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="callback">What the timer calls.</param>
    /// <param name="state">The value given to the callback.</param>
    /// <param name="dueTime">How long until it fires.</param>
    /// <param name="period">Ignored.</param>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Moves the clock forward and fires the timers that are due.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test reach a time limit without waiting for it.</para>
    /// <para>When to use: In a test, after the code under test has started its timer.</para>
    /// <para>Expected outcome: Each timer due by the new time is called once, in the order of its due time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">How far to move the clock.</param>
    public void Advance(TimeSpan span)
    {
        _elapsed += span;
        ManualTimer[] due;
        lock (_timers)
        {
            due = [.. _timers.Where(timer => timer.Due <= _elapsed).OrderBy(timer => timer.Due)];
            foreach (ManualTimer timer in due)
            {
                _timers.Remove(timer);
            }
        }

        foreach (ManualTimer timer in due)
        {
            timer.Fire();
        }
    }

    /// <summary>One timer of the clock.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the callback and the time it is due.</para>
    /// <para>When to use: Made by <see cref="CreateTimer"/>.</para>
    /// <para>Expected outcome: Fires once when the clock reaches its time, unless it was disposed or changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        /// <summary>The time on the clock at which the timer fires.</summary>
        public TimeSpan Due { get; private set; } = TimeSpan.MaxValue;

        /// <summary>Sets when the timer fires.</summary>
        /// <remarks>
        /// <para>Purpose: Ports the change method of a timer.</para>
        /// <para>When to use: By the creator and by code that restarts the timer.</para>
        /// <para>Expected outcome: Due after the given time, or never for an infinite time.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="dueTime">How long until it fires.</param>
        /// <param name="period">Ignored.</param>
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (owner._timers)
            {
                owner._timers.Remove(this);
                if (dueTime == Timeout.InfiniteTimeSpan)
                {
                    Due = TimeSpan.MaxValue;
                    return true;
                }

                Due = owner._elapsed + dueTime;
                owner._timers.Add(this);
            }

            return true;
        }

        /// <summary>Calls the callback.</summary>
        /// <remarks>
        /// <para>Purpose: Runs what the timer was made for.</para>
        /// <para>When to use: By <see cref="Advance"/>.</para>
        /// <para>Expected outcome: The callback runs once with the state.</para>
        /// <para>Exceptions: Whatever the callback throws.</para>
        /// </remarks>
        public void Fire() => callback(state);

        /// <summary>Stops the timer.</summary>
        /// <remarks>
        /// <para>Purpose: A disposed timer never fires.</para>
        /// <para>When to use: When the code under test is done with the timer.</para>
        /// <para>Expected outcome: The timer leaves the clock's list.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public void Dispose()
        {
            lock (owner._timers)
            {
                owner._timers.Remove(this);
            }
        }

        /// <summary>Stops the timer.</summary>
        /// <remarks>
        /// <para>Purpose: The asynchronous form of <see cref="Dispose"/>.</para>
        /// <para>When to use: By code that disposes asynchronously.</para>
        /// <para>Expected outcome: A completed task.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
