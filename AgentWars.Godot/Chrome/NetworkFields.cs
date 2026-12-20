using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Small building blocks that the multiplayer lobby and the join screen share.</summary>
/// <remarks>
/// <para>Purpose: The mockups draw fields as light mint boxes with dark text and labels in small capitals, so one place makes them.</para>
/// <para>When to use: By the lobby and the join screen.</para>
/// <para>Expected outcome: Controls styled with the game's field colors.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NetworkFields
{
    /// <summary>Styles a line field as a light field.</summary>
    /// <remarks>
    /// <para>Purpose: Text fields look like the drop-downs of the theme: the field color, a teal border and dark text.</para>
    /// <para>When to use: When a field is built.</para>
    /// <para>Expected outcome: The same field, styled and 34 pixels high at least.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The field.</param>
    public static LineEdit Light(LineEdit edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        foreach (string state in new[] { "normal", "focus", "read_only" })
        {
            var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Field), BorderColor = ChromeTheme.ToColor(state == "focus" ? ChromeColors.Accent : ChromeColors.FieldBorder), ContentMarginLeft = 10f, ContentMarginRight = 10f, ContentMarginTop = 4f, ContentMarginBottom = 4f };
            box.SetBorderWidthAll(state == "focus" ? 2 : 1);
            box.SetCornerRadiusAll(4);
            edit.AddThemeStyleboxOverride(state, box);
        }

        edit.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        edit.AddThemeColorOverride("font_uneditable_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        edit.AddThemeColorOverride("font_placeholder_color", ChromeTheme.ToColor(ChromeColors.FieldText) with { A = 0.55f });
        edit.AddThemeColorOverride("caret_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        edit.CustomMinimumSize = new Vector2(edit.CustomMinimumSize.X, Math.Max(edit.CustomMinimumSize.Y, 34f));
        return edit;
    }

    /// <summary>Makes a small capital label.</summary>
    /// <remarks>
    /// <para>Purpose: The mockups head each field and table column with spaced capitals in the muted color.</para>
    /// <para>When to use: For a field's label and a table's headings.</para>
    /// <para>Expected outcome: A 11 pixel semi-bold muted label that shows the text in capitals.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, in any case.</param>
    public static Label Caps(string text)
    {
        var label = new Label { Text = text.ToUpperInvariant(), ClipText = true };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Makes the small "NEW" tag that marks an option for several humans.</summary>
    /// <remarks>
    /// <para>Purpose: The mockup tags the options that the reference does not have.</para>
    /// <para>When to use: Beside the label of such a row.</para>
    /// <para>Expected outcome: A small amber box with the word NEW.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static Control NewTag()
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Selection), ContentMarginLeft = 5f, ContentMarginRight = 5f, ContentMarginTop = 0f, ContentMarginBottom = 0f };
        box.SetCornerRadiusAll(3);
        var tag = new PanelContainer { Name = "NewTag", SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        tag.AddThemeStyleboxOverride("panel", box);
        var label = new Label { Text = "NEW" };
        label.AddThemeFontSizeOverride("font_size", 9);
        label.AddThemeFontOverride("font", ChromeTheme.Bold);
        label.AddThemeColorOverride("font_color", new Color("1B2838"));
        tag.AddChild(label);
        return tag;
    }
}
