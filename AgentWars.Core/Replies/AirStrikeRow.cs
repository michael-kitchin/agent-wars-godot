using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Replies;

/// <summary>A row of <c>airStrikes</c> after it is read.</summary>
/// <remarks>
/// <para>Purpose: Holds the unit, the cell and what kind of target it is.</para>
/// <para>When to use: Read from <see cref="ParsedReply.AirStrikes"/>.</para>
/// <para>Expected outcome: A row whose target names one hex code or one visible unit, not both.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit ID as written.</param>
/// <param name="Cell">The target cell.</param>
/// <param name="TargetType">The kind of target.</param>
public sealed record AirStrikeRow(string Unit, HexCell Cell, StrikeTarget TargetType);
