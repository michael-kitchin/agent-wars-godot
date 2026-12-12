namespace AgentWars.Core.Randomness;

/// <summary>One recorded draw.</summary>
/// <remarks>
/// <para>Purpose: Holds which stream drew and what it got, in the order of the whole log.</para>
/// <para>When to use: Read from <see cref="RandomDrawLog.Draws"/>.</para>
/// <para>Expected outcome: A value from 0 up to but not including 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StreamIndex">The index into <see cref="RandomDrawLog.Streams"/>.</param>
/// <param name="Value">The number that was drawn.</param>
public readonly record struct RandomDraw(int StreamIndex, double Value);
