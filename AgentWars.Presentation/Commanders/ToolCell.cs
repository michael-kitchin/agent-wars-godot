namespace AgentWars.Presentation.Commanders;

/// <summary>One cell of the tool groups: a count, and the group's label.</summary>
/// <remarks>
/// <para>Purpose: Carries what the cell draws. The count is the use count of the present consult, and being on is the pressed state.</para>
/// <para>When to use: Made by <see cref="ToolGroupsModel"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The group's id, or <see cref="ToolGroupsModel.EventsId"/>.</param>
/// <param name="Label">The label beside the count.</param>
/// <param name="Count">The uses by all commanders in the present consult.</param>
/// <param name="On">Whether the group is on.</param>
public readonly record struct ToolCell(string Id, string Label, int Count, bool On);
