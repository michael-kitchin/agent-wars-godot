namespace AgentWars.Core.Tests.Support;

/// <summary>A clock that a test moves by hand.</summary>
/// <remarks>
/// <para>Purpose: Lets a test cross a time window without waiting.</para>
/// <para>When to use: Pass it where a <see cref="TimeProvider"/> is taken.</para>
/// <para>Expected outcome: Starts at a fixed instant and moves only through <see cref="Advance"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SettableTimeProvider : TimeProvider
{
    /// <summary>The current instant.</summary>
    /// <remarks>
    /// <para>Purpose: Starts at a fixed time, so file names and windows are the same in every run.</para>
    /// <para>When to use: By the overridden clock.</para>
    /// <para>Expected outcome: Changes only when a test says so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private DateTimeOffset _now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    /// <summary>Gives the instant that the test has set.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the system clock.</para>
    /// <para>When to use: Called by the code under test.</para>
    /// <para>Expected outcome: The current fixed instant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override DateTimeOffset GetUtcNow() => _now;

    /// <summary>Moves the clock forward.</summary>
    /// <remarks>
    /// <para>Purpose: Simulates the passing of time.</para>
    /// <para>When to use: Between the steps of a test.</para>
    /// <para>Expected outcome: <see cref="GetUtcNow"/> is later by the given span.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">How far to move.</param>
    public void Advance(TimeSpan span) => _now += span;
}
