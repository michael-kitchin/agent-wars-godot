using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>A boarding order.</summary>
/// <remarks>
/// <para>Purpose: One land unit boards a ship or an air unit on its own hex when the turn opens, before missiles are launched.</para>
/// <para>When to use: In an <see cref="OrderSet"/>. Every seat may give it.</para>
/// <para>Expected outcome: An immutable value. It is checked when the plan is given and again when the turn opens, and a row that is no longer legal does nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The infantry or armor unit that boards.</param>
/// <param name="Carrier">The ship or air unit it boards.</param>
public readonly record struct BoardingOrder(UnitId Unit, UnitId Carrier);
