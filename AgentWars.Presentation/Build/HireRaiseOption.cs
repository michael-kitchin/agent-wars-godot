using AgentWars.Core.Units;

namespace AgentWars.Presentation.Build;

/// <summary>One unit type that a hex can raise.</summary>
/// <remarks>
/// <para>Purpose: A type with its price label, for the hire panel's type list.</para>
/// <para>When to use: In <see cref="HirePanelModel.Options"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit type.</param>
/// <param name="Label">The label, such as "Infantry (⚒20 + ¤3/turn)".</param>
/// <param name="UnitCost">The production cost of one unit.</param>
/// <param name="Fee">The credits one unit costs now.</param>
public sealed record HireRaiseOption(UnitType Type, string Label, int UnitCost, int Fee);
