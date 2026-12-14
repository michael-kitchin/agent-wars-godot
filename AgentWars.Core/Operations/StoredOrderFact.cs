using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Operations;

/// <summary>The kind and hex of a unit's stored order, as an operation step reads it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>StoredOrderFact</c>: the order type, and for a march or a defend the hex it names.</para>
/// <para>When to use: In <see cref="OperationFacts"/>.</para>
/// <para>Expected outcome: A record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The order type.</param>
/// <param name="Hex">The destination of a march or the post of a defend, or null for another type.</param>
public sealed record StoredOrderFact(StandingOrderType Type, HexCell? Hex);
