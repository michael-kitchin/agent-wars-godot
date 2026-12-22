namespace AgentWars.Host.Protocol;

/// <summary>Asks a client for its draft orders because its clock ran out.</summary>
/// <remarks>
/// <para>Purpose: Draft orders live on the player's computer, so the host must ask for them when time is up.</para>
/// <para>When to use: At zero of a turn clock or a beat clock, to each seat that is not yet Ready.</para>
/// <para>Expected outcome: The client answers with <see cref="TimedReadyRequest"/> or <see cref="TimedBeatReadyRequest"/> within five seconds, and locks its order panel. A seat that does not answer commits nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Clock">The clock that ran out, a turn or a beat.</param>
/// <param name="Number">The turn number or the beat number.</param>
public sealed record SendNow(ClockKind Clock, int Number) : HostMessage;
