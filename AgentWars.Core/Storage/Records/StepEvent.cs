namespace AgentWars.Core.Storage.Records;

/// <summary>An event row of the match file together with the step it belongs to.</summary>
/// <remarks>
/// <para>Purpose: A reader that looks for one type of event across the whole file needs to know where each one happened.</para>
/// <para>When to use: Returned by <see cref="MatchRecordReader.EventsOfType"/>.</para>
/// <para>Expected outcome: The step's key and the row, with no payload read yet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The step that the event belongs to.</param>
/// <param name="Row">The event's row.</param>
public sealed record StepEvent(StepKey Step, RecordRow Row);
