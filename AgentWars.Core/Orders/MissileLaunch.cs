using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>A missile launch order.</summary>
/// <remarks>
/// <para>Purpose: One missile is launched at a hex that its seat has explored.</para>
/// <para>When to use: In an <see cref="OrderSet"/>.</para>
/// <para>Expected outcome: An immutable value. It is checked before it is carried out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The missile.</param>
/// <param name="Target">The strategic hex it strikes.</param>
public readonly record struct MissileLaunch(UnitId Unit, HexCell Target);
