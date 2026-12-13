using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>An air strike order.</summary>
/// <remarks>
/// <para>Purpose: One air unit strikes units or infrastructure in a hex within range.</para>
/// <para>When to use: In an <see cref="OrderSet"/>.</para>
/// <para>Expected outcome: An immutable value. It is checked before it is carried out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="Target">The strategic hex it strikes.</param>
/// <param name="TargetType">What it strikes.</param>
public readonly record struct AirStrike(UnitId Unit, HexCell Target, StrikeTarget TargetType);
