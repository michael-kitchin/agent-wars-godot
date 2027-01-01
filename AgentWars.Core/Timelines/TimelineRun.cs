namespace AgentWars.Core.Timelines;

/// <summary>A stretch of steps that follow one another: turns in a row, or beats in a row of one battle.</summary>
/// <remarks>
/// <para>Purpose: One line of the connection is limited, so a list of steps is sent as runs and not step by step.</para>
/// <para>When to use: Made by <see cref="TimelineRuns.Pack"/> and read by <see cref="TimelineRuns.Unpack"/>.</para>
/// <para>Expected outcome: For turns, <see cref="Count"/> turns from <see cref="Turn"/>, with no battle and beat 0. For a battle, <see cref="Count"/> beats from <see cref="Beat"/> of one turn's battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The first turn, or the battle's turn.</param>
/// <param name="Battle">The battle's ID, or null for turns.</param>
/// <param name="Beat">The first beat, or 0 for turns.</param>
/// <param name="Count">How many steps the run holds.</param>
public sealed record TimelineRun(int Turn, string? Battle, int Beat, int Count);
