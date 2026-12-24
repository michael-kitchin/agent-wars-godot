using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The small controls that the commander popover builds its fields from.</summary>
/// <remarks>
/// <para>Purpose: Keeps the popover's look in one place: notes and text fields.</para>
/// <para>When to use: When the commander popover builds its fields.</para>
/// <para>Expected outcome: Each method returns a new control with the popover's style.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CommanderPopoverParts
{
    /// <summary>Makes a wrapped note label, hidden until it has text.</summary>
    /// <remarks>
    /// <para>Purpose: The key note, the model status and the doctrine description share one look.</para>
    /// <para>When to use: When the note fields are made.</para>
    /// <para>Expected outcome: A hidden 12 px label in the muted or error color. The form that holds it gives it the width of its note rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static Label Note(bool error)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(error ? ChromeColors.ErrorText : ChromeColors.MutedText));
        return label;
    }

    /// <summary>Makes a text field in the console's field style.</summary>
    /// <remarks>
    /// <para>Purpose: The nickname and key fields share one look.</para>
    /// <para>When to use: When the fields are built.</para>
    /// <para>Expected outcome: A named text field with its frame and colors, and a muted placeholder when asked. The form gives it its width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The node name.</param>
    /// <param name="mutedPlaceholder">Whether the placeholder text is muted.</param>
    internal static LineEdit Field(string name, bool mutedPlaceholder = false)
    {
        var edit = new LineEdit { Name = name, CustomMinimumSize = new Vector2(0f, 30f) };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Field), BorderColor = ChromeTheme.ToColor(ChromeColors.FieldBorder), ContentMarginLeft = 8f, ContentMarginRight = 8f };
        box.SetBorderWidthAll(1);
        edit.AddThemeStyleboxOverride("normal", box);
        edit.AddThemeStyleboxOverride("focus", box);
        edit.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        if (mutedPlaceholder)
        {
            edit.AddThemeColorOverride("font_placeholder_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        }

        edit.AddThemeColorOverride("caret_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        return edit;
    }
}
