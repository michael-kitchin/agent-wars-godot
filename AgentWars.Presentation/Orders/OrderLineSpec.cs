using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Orders;

/// <summary>One line that the map draws for an order.</summary>
/// <remarks>
/// <para>Purpose: Says where a line runs and how it looks, without knowing how it is drawn.</para>
/// <para>When to use: Produced by <see cref="OrderLines"/> and read by the order layer.</para>
/// <para>Expected outcome: An immutable record with at least two hexes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Style">The stroke.</param>
/// <param name="Hexes">The hexes the line passes, in order.</param>
/// <param name="Arrow">Whether the line ends in an arrowhead.</param>
/// <param name="Preview">Whether the line is a hover preview, drawn paler.</param>
/// <param name="Flows">Whether the line's dashes, or a band on a solid line, move slowly toward the target. March lines and ferry drafts flow, and hover previews and attack lines do not.</param>
/// <param name="Arcs">Whether the line rises into the arc of a flight. Ferries, air strikes, air drops and missile launches arc, and ground routes stay on the relief.</param>
public sealed record OrderLineSpec(OrderLineStyle Style, ImmutableArray<HexCell> Hexes, bool Arrow, bool Preview = false, bool Flows = false, bool Arcs = false);
