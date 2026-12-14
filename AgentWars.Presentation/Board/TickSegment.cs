using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>One fortification tick, from the hex edge toward its middle.</summary>
/// <remarks>
/// <para>Purpose: The ground layer needs a segment for each tick, not a polygon.</para>
/// <para>When to use: The result of <see cref="FortificationTicks.Segments"/>.</para>
/// <para>Expected outcome: <c>From</c> lies on an edge and <c>To</c> lies inward.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The outer end, on the edge.</param>
/// <param name="To">The inner end.</param>
public readonly record struct TickSegment(PlanePoint From, PlanePoint To);
