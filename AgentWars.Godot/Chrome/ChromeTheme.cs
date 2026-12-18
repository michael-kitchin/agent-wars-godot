using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The one Godot theme of the client's interface.</summary>
/// <remarks>
/// <para>Purpose: Builds a <see cref="Theme"/> from <see cref="ChromeColors"/>, so every panel, button, dropdown and label of the client looks the same and no screen sets a color by hand.</para>
/// <para>When to use: Set the result as the theme of the interface's root control.</para>
/// <para>Expected outcome: Dark blue panels with light text, teal buttons, and a muted look for disabled controls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ChromeTheme
{
    /// <summary>The font size of text.</summary>
    private const int FontSize = 13;

    /// <summary>The semibold face of the reference's bar numbers, names and headings.</summary>
    /// <remarks>
    /// <para>Purpose: The reference uses font weight 600 for the top bar, the callout and the count badge. Godot picks the nearest installed weight.</para>
    /// <para>When to use: As a font override on a label.</para>
    /// <para>Expected outcome: The same family as the theme at weight 600.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SystemFont SemiBold { get; } = FontOf(600);

    /// <summary>The bold face of the map's count badges and of the dice chips.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws both with a bold system font on its canvas.</para>
    /// <para>When to use: For text that stands on the map.</para>
    /// <para>Expected outcome: The same family as the theme at weight 700.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SystemFont Bold { get; } = FontOf(700);

    /// <summary>Makes the interface's font at one weight.</summary>
    /// <remarks>
    /// <para>Purpose: Every face of the client has the same family.</para>
    /// <para>When to use: By the fonts of this class.</para>
    /// <para>Expected outcome: A system font.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weight">The weight, 400 for plain text.</param>
    private static SystemFont FontOf(int weight) => new() { FontNames = ["system-ui", "Segoe UI", "Segoe UI Symbol", "sans-serif"], FontWeight = weight };

    /// <summary>Builds the theme.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the styles of the controls that the client uses.</para>
    /// <para>When to use: Once, when the interface starts.</para>
    /// <para>Expected outcome: A theme.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static Theme Build()
    {
        var theme = new Theme { DefaultFontSize = FontSize, DefaultFont = FontOf(400) };
        theme.SetColor("font_color", "Label", ToColor(ChromeColors.Text));
        foreach (string type in new[] { "Button", "OptionButton", "CheckBox" })
        {
            theme.SetColor("font_color", type, ToColor(ChromeColors.Text));
            theme.SetColor("font_hover_color", type, ToColor(ChromeColors.Text));
            theme.SetColor("font_pressed_color", type, ToColor(ChromeColors.Text));
            theme.SetColor("font_focus_color", type, ToColor(ChromeColors.Text));
            theme.SetColor("font_disabled_color", type, ToColor(ChromeColors.DisabledText));
        }

        foreach (string type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, Box(ChromeColors.ButtonFace, ChromeColors.ButtonBorder, 2, 1));
            theme.SetStylebox("hover", type, Box(ChromeColors.ButtonHover, ChromeColors.ButtonBorder, 2, 1));
            theme.SetStylebox("pressed", type, Box(ChromeColors.ButtonHover, ChromeColors.ButtonBorder, 2, 1));
            theme.SetStylebox("focus", type, Box(ChromeColors.ButtonFace, ChromeColors.ButtonBorder, 2, 1, true));
            theme.SetStylebox("disabled", type, Box(ChromeColors.ButtonDisabled, ChromeColors.ButtonDisabledBorder, 2, 1));
        }

        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            theme.SetStylebox(state, "OptionButton", Box(ChromeColors.Field, ChromeColors.FieldBorder, 2, 1));
        }

        foreach (string color in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
        {
            theme.SetColor(color, "OptionButton", ToColor(ChromeColors.FieldText));
        }

        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
        {
            theme.SetStylebox(state, "CheckBox", new StyleBoxEmpty());
        }

        theme.SetIcon("unchecked", "CheckBox", ChromeIcons.CheckBoxOff);
        theme.SetIcon("checked", "CheckBox", ChromeIcons.CheckBoxOn);
        theme.SetIcon("unchecked_disabled", "CheckBox", ChromeIcons.CheckBoxOff);
        theme.SetIcon("checked_disabled", "CheckBox", ChromeIcons.CheckBoxOn);
        theme.SetConstant("h_separation", "CheckBox", 10);
        theme.SetStylebox("panel", "PanelContainer", Box(ChromeColors.Panel, ChromeColors.Border, 6, 1));
        theme.SetStylebox("panel", "PopupMenu", Box(ChromeColors.Panel, ChromeColors.Border, 2, 1));
        theme.SetColor("font_color", "PopupMenu", ToColor(ChromeColors.Text));
        theme.SetColor("font_hover_color", "PopupMenu", ToColor(ChromeColors.Text));
        foreach (string icon in new[] { "radio_checked", "radio_unchecked", "radio_checked_disabled", "radio_unchecked_disabled" })
        {
            ImageTexture mark = ChromeIcons.Radio(icon.Contains("_checked", StringComparison.Ordinal) && !icon.Contains("unchecked", StringComparison.Ordinal));
            theme.SetIcon(icon, "PopupMenu", mark);
            theme.SetIcon(icon, "CheckBox", mark);
        }

        theme.SetStylebox("hover", "PopupMenu", Box(ChromeColors.ButtonHover, ChromeColors.ButtonHover, 2, 0));
        return theme;
    }

    /// <summary>Makes a Godot color from a presentation color.</summary>
    /// <remarks>
    /// <para>Purpose: The presentation project knows no engine type.</para>
    /// <para>When to use: Wherever a screen needs a color of the interface.</para>
    /// <para>Expected outcome: The same color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The presentation color.</param>
    public static Color ToColor(RgbColor color) => new(color.R / 255f, color.G / 255f, color.B / 255f);

    /// <summary>Makes a flat button box with the room that a dialog's buttons have.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's dialog buttons have 1 rem at the sides and 0.5 rem above and below, where the theme's buttons have less.</para>
    /// <para>When to use: For the buttons of a dialog.</para>
    /// <para>Expected outcome: A box in the button face color with the given room.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    /// <param name="horizontal">The room at the sides.</param>
    /// <param name="vertical">The room above and below.</param>
    public static StyleBoxFlat PaddedButtonBox(RgbColor fill, int horizontal, int vertical)
    {
        StyleBoxFlat box = Box(fill, ChromeColors.ButtonBorder, 2, 1);
        box.ContentMarginLeft = horizontal;
        box.ContentMarginRight = horizontal;
        box.ContentMarginTop = vertical;
        box.ContentMarginBottom = vertical;
        return box;
    }

    /// <summary>Makes a flat box with a border.</summary>
    /// <remarks>
    /// <para>Purpose: The one stylebox shape of the theme.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A stylebox with margins that keep text off the border.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill color.</param>
    /// <param name="border">The border color.</param>
    /// <param name="radius">The corner radius.</param>
    /// <param name="width">The border width.</param>
    /// <param name="outlineOnly">True for a focus outline that leaves the face showing.</param>
    private static StyleBoxFlat Box(RgbColor fill, RgbColor border, int radius, int width, bool outlineOnly = false)
    {
        var box = new StyleBoxFlat { DrawCenter = !outlineOnly, BgColor = ToColor(fill), BorderColor = ToColor(border), ContentMarginLeft = 10f, ContentMarginRight = 10f, ContentMarginTop = 6f, ContentMarginBottom = 6f };
        box.SetCornerRadiusAll(radius);
        box.SetBorderWidthAll(width);
        return box;
    }
}
