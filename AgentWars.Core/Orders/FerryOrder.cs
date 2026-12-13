using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>A ferry order.</summary>
/// <remarks>
/// <para>Purpose: One air unit flies along a chain of its owner's airports to another airport.</para>
/// <para>When to use: In an <see cref="OrderSet"/>.</para>
/// <para>Expected outcome: An immutable value. It is checked before it is carried out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="Destination">The airport it ends at.</param>
public readonly record struct FerryOrder(UnitId Unit, HexCell Destination);
