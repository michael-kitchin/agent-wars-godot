using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>A ranged attack order.</summary>
/// <remarks>
/// <para>Purpose: One unit fires at a hex in its weapon range.</para>
/// <para>When to use: In an <see cref="OrderSet"/>.</para>
/// <para>Expected outcome: An immutable value. It is checked before it is carried out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit that fires.</param>
/// <param name="Target">The strategic hex it fires at.</param>
public readonly record struct RangedAttack(UnitId Unit, HexCell Target);
