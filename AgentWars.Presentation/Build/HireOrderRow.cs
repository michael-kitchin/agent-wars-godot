using AgentWars.Core.Units;

namespace AgentWars.Presentation.Build;

/// <summary>One hire order that is waiting for the end of the turn.</summary>
/// <remarks>
/// <para>Purpose: An order of the seat on this hex with its line and the unit that a rehire names.</para>
/// <para>When to use: In <see cref="HirePanelModel.Orders"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The order's number for the seat.</param>
/// <param name="Label">The line, such as "2 Infantry (⚒20 + ¤3/turn)".</param>
/// <param name="Unit">The unit that a rehire names, or null for a raise.</param>
public sealed record HireOrderRow(int Number, string Label, UnitId? Unit);
