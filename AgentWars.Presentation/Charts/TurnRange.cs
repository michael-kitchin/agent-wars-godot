namespace AgentWars.Presentation.Charts;

/// <summary>A range of turns on a chart's axis.</summary>
/// <remarks>
/// <para>Purpose: A zoomed or panned view may start between two turns, so both ends are numbers and not whole turns.</para>
/// <para>When to use: By <see cref="ChartTurnWindow"/> and the views that draw a turn axis.</para>
/// <para>Expected outcome: An immutable value with <see cref="Min"/> at most <see cref="Max"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Min">The first turn shown.</param>
/// <param name="Max">The last turn shown.</param>
public readonly record struct TurnRange(double Min, double Max);
