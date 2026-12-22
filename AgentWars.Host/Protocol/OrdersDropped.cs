using System.Collections.Immutable;

namespace AgentWars.Host.Protocol;

/// <summary>Tells a seat which of its draft orders the host dropped when time ran out.</summary>
/// <remarks>
/// <para>Purpose: The host keeps the legal draft orders and drops the bad ones, and the player must be able to see what was dropped.</para>
/// <para>When to use: After a <see cref="TimedReadyRequest"/> or a <see cref="TimedBeatReadyRequest"/> that held orders that were not legal.</para>
/// <para>Expected outcome: One sentence for each dropped order. Each reason names only what the seat's own view shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Clock">Whether the orders were for a turn or a beat.</param>
/// <param name="Problems">The reasons, one for each dropped order.</param>
public sealed record OrdersDropped(ClockKind Clock, ImmutableArray<string> Problems) : HostMessage;
