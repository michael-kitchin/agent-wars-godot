namespace AgentWars.Host.Protocol;

/// <summary>Tells a client that a clock started, stopped, went on or ended.</summary>
/// <remarks>
/// <para>Purpose: Lets a client show the time that is left. The client counts down by itself while <see cref="Running"/> is true, and the host's clock decides what happens at zero.</para>
/// <para>When to use: When a clock starts, stops, goes on, ends or changes, and to a client that attaches while one runs. Never when the turn timer is off.</para>
/// <para>Expected outcome: A total of zero means that no clock of this kind is active. A beat clock reaches only the seats that see the battle's hex, so that no other seat can count beats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Clock">The clock.</param>
/// <param name="TotalMilliseconds">The whole time of the clock, or zero when none is active.</param>
/// <param name="RemainingMilliseconds">The time left when this message was made.</param>
/// <param name="Running">Whether the time is running down.</param>
public sealed record ClockUpdate(ClockKind Clock, long TotalMilliseconds, long RemainingMilliseconds, bool Running) : HostMessage;
