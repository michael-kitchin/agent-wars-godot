namespace AgentWars.Presentation.Settings;

/// <summary>One locked option on the Match tab of Settings.</summary>
/// <remarks>
/// <para>Purpose: Carries the label, the value as the new-game screen words it, and the tip of the same control there. A check shows On or Off.</para>
/// <para>When to use: Made by <see cref="MatchTabModel"/>.</para>
/// <para>Expected outcome: An immutable value. A row that the version does not offer carries the reference's "not available" tip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The row's name, for the control's node.</param>
/// <param name="Label">The label at the left.</param>
/// <param name="Value">What the locked control shows.</param>
/// <param name="Tip">The control's tip.</param>
/// <param name="IsCheck">Whether the control is a check box, whose value is On or Off.</param>
public sealed record MatchTabRow(string Name, string Label, string Value, string Tip, bool IsCheck = false);
