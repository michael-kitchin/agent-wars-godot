using AgentWars.Core.Seats;

namespace AgentWars.Core.Storage.Records;

/// <summary>An event row of the match file, without its payload.</summary>
/// <remarks>
/// <para>Purpose: Names an event so a viewer can pick the ones it wants before it reads their payloads.</para>
/// <para>When to use: Returned by <see cref="MatchRecordReader.EventsOf"/>.</para>
/// <para>Expected outcome: The type and the seat that may see the row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sequence">The row's order in the file.</param>
/// <param name="Type">The event's type.</param>
/// <param name="Version">The payload's version.</param>
/// <param name="Seat">The only seat that may see the row, or null.</param>
public sealed record RecordRow(long Sequence, string Type, int Version, SeatId? Seat);
