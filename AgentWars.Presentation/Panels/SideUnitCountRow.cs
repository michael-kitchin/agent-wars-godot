using AgentWars.Core.Units;

namespace AgentWars.Presentation.Panels;

/// <summary>One line of the unit counts of a side.</summary>
/// <remarks>
/// <para>Purpose: The count of one unit type that a side has.</para>
/// <para>When to use: In <see cref="SideUnitCounts"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit type.</param>
/// <param name="Label">The type's name in the lists, such as Infantry.</param>
/// <param name="Count">How many units of the type.</param>
public sealed record SideUnitCountRow(UnitType Type, string Label, int Count);
