using AgentWars.Presentation.Forms;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>Opens a section of a form of match options.</summary>
/// <remarks>
/// <para>Purpose: Draws the section head of <see cref="OptionFormLook"/> once for the forms that share it.</para>
/// <para>When to use: Before the rows of each section.</para>
/// <para>Expected outcome: The divider, the gap and the title, each as a whole row of the form.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FormSections
{
    /// <summary>Adds a section's head.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a section.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: Three rows are added. Nothing closes the section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="form">The form.</param>
    /// <param name="title">The section's title.</param>
    public static void AddHead(FormColumns form, string title)
    {
        form.AddWide(new ColorRect { CustomMinimumSize = new Vector2(0f, OptionFormLook.DividerHeight), Color = ChromeTheme.ToColor(ChromeColors.Divider) });
        form.AddWide(new Control { CustomMinimumSize = new Vector2(0f, OptionFormLook.GapUnderDivider) });
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", OptionFormLook.TitleFontSize);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        form.AddWide(label);
    }
}
