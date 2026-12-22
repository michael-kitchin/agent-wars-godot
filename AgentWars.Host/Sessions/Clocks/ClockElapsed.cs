namespace AgentWars.Host.Sessions.Clocks;

/// <summary>A countdown of the session reached zero.</summary>
/// <remarks>
/// <para>Purpose: Brings the end of a countdown into the session's event loop, the only place that changes match state.</para>
/// <para>When to use: Posted by a <see cref="SessionClock"/> only.</para>
/// <para>Expected outcome: The loop ignores an event whose generation is no longer the clock's current one, so a clock that was stopped or started again never acts on an old end.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Slot">The countdown.</param>
/// <param name="Generation">The number of the start that made it.</param>
internal sealed record ClockElapsed(ClockSlot Slot, long Generation) : SessionEvent;
