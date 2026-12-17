using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The group titles and rows that the pages of Settings share.</summary>
/// <remarks>
/// <para>Purpose: The rows of board 13 are built in one place, so the This computer tab and the About tab look the same (rule 06).</para>
/// <para>When to use: A page of Settings calls them while it builds.</para>
/// <para>Expected outcome: A muted title, and rows 34 px high with a rule under each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SettingsRows
{
    /// <summary>Makes a group heading.</summary>
    /// <remarks>
    /// <para>Purpose: The muted small caps of board 13.</para>
    /// <para>When to use: Once for each group.</para>
    /// <para>Expected outcome: A label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The heading.</param>
    /// <returns>The label.</returns>
    public static Label Heading(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Adds a row with its label at the left, its control at the right and a rule under it.</summary>
    /// <remarks>
    /// <para>Purpose: The rows of board 13. The row and its rule are two children of the page, so the page's separation shows between them as before.</para>
    /// <para>When to use: Once for each setting.</para>
    /// <para>Expected outcome: A row 34 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="page">The page to add to.</param>
    /// <param name="text">The label.</param>
    /// <param name="control">The control.</param>
    public static void AddRow(Container page, string text, Control control)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 34f) };
        row.AddChild(new Label { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center });
        control.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(control);
        page.AddChild(row);
        page.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider) });
    }
}
