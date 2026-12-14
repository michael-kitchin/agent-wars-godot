using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Board;

/// <summary>One mark on a cell of the close view.</summary>
/// <remarks>
/// <para>Purpose: The close view draws airports, seaports, city cells and rubble on the tactical cells that have them.</para>
/// <para>When to use: Returned by <see cref="InfraMarks.Close"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The strategic hex that holds the cell.</param>
/// <param name="Cell">The tactical cell that carries the mark.</param>
/// <param name="Kind">What the mark shows.</param>
public readonly record struct InfraMark(HexCell Hex, HexCell Cell, InfraKind Kind);
