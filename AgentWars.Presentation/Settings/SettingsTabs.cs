namespace AgentWars.Presentation.Settings;

/// <summary>Decides which tabs of the Settings dialog show.</summary>
/// <remarks>
/// <para>Purpose: The Match tab shows only when a match or a replay supplies values and the tab would hold at least one row, so Settings never opens on an empty page.</para>
/// <para>When to use: By the Settings dialog each time the match's options change.</para>
/// <para>Expected outcome: A pure answer, tested without Godot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SettingsTabs
{
    /// <summary>Tells whether the Match tab shows.</summary>
    /// <remarks>
    /// <para>Purpose: A replay of a recording has the recording's own values, so it keeps the tab. No match, or a model with no rows, hides it.</para>
    /// <para>When to use: When a view or a replay gives the dialog its match options, or none.</para>
    /// <para>Expected outcome: True only when there are values and at least one row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasMatch">Whether a match or a replay supplies values.</param>
    /// <param name="matchRowCount">The rows that the Match tab would hold.</param>
    public static bool ShowsMatch(bool hasMatch, int matchRowCount) => hasMatch && matchRowCount > 0;
}
