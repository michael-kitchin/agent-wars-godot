using AgentWars.Godot.Chrome.Forms;
using AgentWars.Presentation.Forms;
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

    /// <summary>Adds a row with its label at the left, its control in the control column and a rule under it.</summary>
    /// <remarks>
    /// <para>Purpose: The rows of board 13, laid out in the page's form so that every row's label and control line up. The rule is a wide row of the form.</para>
    /// <para>When to use: Once for each setting.</para>
    /// <para>Expected outcome: A row 34 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="form">The form to add to.</param>
    /// <param name="text">The label.</param>
    /// <param name="control">The control.</param>
    /// <param name="kind">What the control is.</param>
    public static void AddRow(FormColumns form, string text, Control control, FieldKind kind)
    {
        form.AddPair(new Label { Text = text }, control, kind);
        form.AddWide(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider) });
    }

    /// <summary>Makes the form that a page of Settings holds its rows in.</summary>
    /// <remarks>
    /// <para>Purpose: Every page uses the same rows 34 px high with 2 px between them.</para>
    /// <para>When to use: Once for each page.</para>
    /// <para>Expected outcome: A one-pair form.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static FormColumns NewForm() => new() { RowMinHeight = 34f, RowGap = 2f };
}
