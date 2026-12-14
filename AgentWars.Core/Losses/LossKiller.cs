using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>A unit that took part in a kill.</summary>
/// <remarks>
/// <para>Purpose: The reference lists the foreign units that killed a loss, with their types.</para>
/// <para>When to use: In the attribution of a lost unit.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Type">Its type.</param>
public sealed record LossKiller(UnitId Unit, UnitType Type);
