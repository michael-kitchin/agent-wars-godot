namespace AgentWars.Core.Tests.Support;

/// <summary>A clock that only moves when a test moves it.</summary>
/// <remarks>
/// <para>Purpose: Lets a test spend the ten minutes of a consultation at once.</para>
/// <para>When to use: Pass it as the time provider of a consultation.</para>
/// <para>Expected outcome: Timestamps count milliseconds from zero and change only through <see cref="Advance"/>. Timers are the system's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StepClock : TimeProvider
{
    /// <summary>The time of the clock in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the only state of the clock, which moves only when a test says so.</para>
    /// <para>When to use: Read by GetTimestamp and changed by Advance, through interlocked calls.</para>
    /// <para>Expected outcome: Zero until the clock is advanced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _now;

    public override long TimestampFrequency => 1000;

    public override long GetTimestamp() => Interlocked.Read(ref _now);

    /// <summary>Moves the clock forward.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test pass time without waiting.</para>
    /// <para>When to use: In a test, inside a scripted reply, to spend the budget of a consultation.</para>
    /// <para>Expected outcome: The timestamp grows by the span, in whole milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">How far to move the clock.</param>
    public void Advance(TimeSpan span) => Interlocked.Add(ref _now, (long)span.TotalMilliseconds);
}
