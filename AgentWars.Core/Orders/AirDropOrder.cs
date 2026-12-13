using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>An air drop order.</summary>
/// <remarks>
/// <para>Purpose: One air unit drops the infantry it carries onto a land hex within range.</para>
/// <para>When to use: In an <see cref="OrderSet"/>.</para>
/// <para>Expected outcome: An immutable value. It is checked before it is carried out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="Target">The hex the infantry land on.</param>
public readonly record struct AirDropOrder(UnitId Unit, HexCell Target);
