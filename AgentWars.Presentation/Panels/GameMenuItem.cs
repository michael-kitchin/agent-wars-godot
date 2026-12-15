namespace AgentWars.Presentation.Panels;

/// <summary>One entry of the game menu.</summary>
/// <remarks>
/// <para>Purpose: What the menu draws and what a click does: the label, the key on the right, the checkbox, whether it can be used, and its tip.</para>
/// <para>When to use: In <see cref="GameMenuModel"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Action">What the entry does.</param>
/// <param name="Label">The words, or empty for a line.</param>
/// <param name="Key">The key shown on the right, or null.</param>
/// <param name="IsCheckbox">Whether the entry is a checkbox.</param>
/// <param name="IsChecked">Whether the checkbox is on.</param>
/// <param name="IsEnabled">Whether a click does anything.</param>
public sealed record GameMenuItem(GameMenuAction Action, string Label, string? Key, bool IsCheckbox, bool IsChecked, bool IsEnabled)
{
    /// <summary>The entry's tip.</summary>
    /// <remarks>
    /// <para>Purpose: Every entry has its tip, the disabled ones too.</para>
    /// <para>When to use: Set when the entry is made, and read by the menu.</para>
    /// <para>Expected outcome: The tip, or empty for a line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Tip { get; init; }
}
