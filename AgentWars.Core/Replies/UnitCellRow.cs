using AgentWars.Core.Geometry;

namespace AgentWars.Core.Replies;

/// <summary>A row of a unit and a cell, as ferries, air drops and missile launches are.</summary>
/// <remarks>
/// <para>Purpose: Holds what the reader found in one row of <c>ferryOrders</c>, <c>airDrops</c> or <c>missileLaunches</c>.</para>
/// <para>When to use: Read from <see cref="ParsedReply"/>.</para>
/// <para>Expected outcome: The unit ID as written and the cell its hex code names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit ID as written.</param>
/// <param name="Cell">The destination or target cell.</param>
public sealed record UnitCellRow(string Unit, HexCell Cell);
