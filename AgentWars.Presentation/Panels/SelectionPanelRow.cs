using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Panels;

/// <summary>One unit row of the selection panel.</summary>
/// <remarks>
/// <para>Purpose: The type's symbol, the origin flag and name, the hex code of a unit in another hex, its order in the words of the Orders tab, and the Dismiss step.</para>
/// <para>When to use: Listed by <see cref="SelectionPanelModel.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="ElsewhereCode">The code of the unit's hex when it is not the panel's hex, else null.</param>
/// <param name="OrderText">The unit's queued order, or "No orders".</param>
/// <param name="HasOrder">Whether the unit has a queued order that the row can cancel.</param>
/// <param name="Dismiss">The Dismiss step.</param>
public sealed record SelectionPanelRow(BoardUnit Unit, string? ElsewhereCode, string OrderText, bool HasOrder, DismissStep Dismiss);
