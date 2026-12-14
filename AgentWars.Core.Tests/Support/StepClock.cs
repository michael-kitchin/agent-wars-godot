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
    private long _now;

    public override long TimestampFrequency => 1000;

    public override long GetTimestamp() => Interlocked.Read(ref _now);

    public void Advance(TimeSpan span) => Interlocked.Add(ref _now, (long)span.TotalMilliseconds);
}
