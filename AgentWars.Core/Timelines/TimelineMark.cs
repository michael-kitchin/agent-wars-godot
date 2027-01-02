namespace AgentWars.Core.Timelines;

/// <summary>A recorded frame of a step and its place in the match.</summary>
/// <remarks>
/// <para>Purpose: The order of the timeline comes from the order in which the frames were recorded, so a mark holds both.</para>
/// <para>When to use: Read from a match file or a recording and given to <see cref="TimelineOrder"/>.</para>
/// <para>Expected outcome: A step and a number that grows with every record of the file. A step that was written again has several marks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The step that the frame shows.</param>
/// <param name="Sequence">The frame's place in the order of writing.</param>
public sealed record TimelineMark(TimelineStep Step, long Sequence);
