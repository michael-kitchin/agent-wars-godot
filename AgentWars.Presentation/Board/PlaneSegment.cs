using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>A straight line between two points of a plane.</summary>
/// <remarks>
/// <para>Purpose: A hatch is a set of lines, not of polygons.</para>
/// <para>When to use: The lines of <see cref="Panels.LegendHatch"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">One end.</param>
/// <param name="To">The other.</param>
public readonly record struct PlaneSegment(PlanePoint From, PlanePoint To);
