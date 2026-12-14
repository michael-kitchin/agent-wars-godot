using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>One unit in a loss note.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's LostUnit.</para>
/// <para>When to use: In the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit's type.</param>
/// <param name="DisplayName">The label that players see, such as "I Infantry".</param>
/// <param name="Unit">The unit's ID, or null for a note that has none.</param>
/// <param name="Attribution">Who is to blame, or null when none was worked out.</param>
public sealed record LostUnit(UnitType Type, string DisplayName, UnitId? Unit, LossAttribution? Attribution = null);
