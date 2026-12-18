using AgentWars.Core.Seats;

namespace AgentWars.Core.Storage.Records;

/// <summary>One event of a match that the recorder keeps in the file.</summary>
/// <remarks>
/// <para>Purpose: Names a fact of a step, with the one seat that may see it, and holds its payload until the writer turns it into JSON.</para>
/// <para>When to use: By the recorder, for each event of a step.</para>
/// <para>Expected outcome: A payload that cannot be written is stored as a <c>record_failed</c> event with this record's type, and never blocks the file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The step in which the event happened.</param>
/// <param name="Type">The event's type, such as <c>strategic_resolution</c>.</param>
/// <param name="Seat">The only seat that may see the row, or null for a row of every side.</param>
/// <param name="Payload">The facts, made into compressed JSON by the writer.</param>
public sealed record MatchRecord(StepKey Step, string Type, SeatId? Seat, object Payload);
