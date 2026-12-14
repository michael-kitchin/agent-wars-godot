using AgentWars.Core.Units;

namespace AgentWars.Presentation.Orders;

/// <summary>One line of the Orders tab.</summary>
/// <remarks>
/// <para>Purpose: Gives the tab the words of a queued order, so the screen only copies them.</para>
/// <para>When to use: Listed by <see cref="OrderRows.Of"/>.</para>
/// <para>Expected outcome: An immutable row. A row ends with a cancel control: a march sends a cancel edit, a draft is removed in the client.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Group">The group that lists it.</param>
/// <param name="Unit">The ordered unit.</param>
/// <param name="UnitName">The unit's printed name.</param>
/// <param name="OriginCode">The code of the unit's origin flag, or null.</param>
/// <param name="Detail">The second line, such as "→ E5 · 1h · Ferry".</param>
/// <param name="IsDraft">Whether the order is a draft of the client (true) or a standing march on the host (false).</param>
public sealed record OrderRow(OrderGroup Group, UnitId Unit, string UnitName, string? OriginCode, string Detail, bool IsDraft);
