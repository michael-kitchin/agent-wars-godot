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
    /// <para>Expected outcome: A system font that takes the production sign from <see cref="ProductionSignFont"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weight">The weight, 400 for plain text.</param>
    private static SystemFont FontOf(int weight) => new() { FontNames = ["system-ui", "Segoe UI", "Segoe UI Symbol", "sans-serif"], FontWeight = weight, Fallbacks = [ProductionSignFont.Font] };

    /// <summary>Builds the theme.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the styles of the controls that the client uses.</para>
    /// <para>When to use: Once, when the interface starts.</para>
    /// <para>Expected outcome: A theme.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static Theme Build()
    {
        SystemFont plain = FontOf(400);
        var theme = new Theme { DefaultFontSize = FontSize, DefaultFont = plain };
        GC.KeepAlive(plain);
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
            theme.PutStylebox("normal", type, Box(ChromeColors.ButtonFace, ChromeColors.ButtonBorder, 2, 1));
            theme.PutStylebox("hover", type, Box(ChromeColors.ButtonHover, ChromeColors.ButtonBorder, 2, 1));
            theme.PutStylebox("pressed", type, Box(ChromeColors.ButtonHover, ChromeColors.ButtonBorder, 2, 1));
            theme.PutStylebox("focus", type, Box(ChromeColors.ButtonFace, ChromeColors.ButtonBorder, 2, 1, true));
            theme.PutStylebox("disabled", type, Box(ChromeColors.ButtonDisabled, ChromeColors.ButtonDisabledBorder, 2, 1));
        }

        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            theme.PutStylebox(state, "OptionButton", Box(ChromeColors.Field, ChromeColors.FieldBorder, 2, 1));
        }

        foreach (string color in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
        {
            theme.SetColor(color, "OptionButton", ToColor(ChromeColors.FieldText));
        }

        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
        {
            theme.PutStylebox(state, "CheckBox", new StyleBoxEmpty());
        }

        theme.PutIcon("unchecked", "CheckBox", ChromeIcons.CheckBoxOff);
        theme.PutIcon("checked", "CheckBox", ChromeIcons.CheckBoxOn);
        theme.PutIcon("unchecked_disabled", "CheckBox", ChromeIcons.CheckBoxOff);
        theme.PutIcon("checked_disabled", "CheckBox", ChromeIcons.CheckBoxOn);
        theme.SetConstant("h_separation", "CheckBox", 10);
        theme.PutStylebox("panel", "PanelContainer", Box(ChromeColors.Panel, ChromeColors.Border, ChromeMetrics.PanelRadius, 1));
        theme.PutStylebox("panel", "PopupMenu", Box(ChromeColors.Panel, ChromeColors.Border, ChromeMetrics.PanelRadius, 1));
        theme.SetColor("font_color", "PopupMenu", ToColor(ChromeColors.Text));
        theme.SetColor("font_hover_color", "PopupMenu", ToColor(ChromeColors.Text));
        foreach (string icon in new[] { "radio_checked", "radio_unchecked", "radio_checked_disabled", "radio_unchecked_disabled" })
        {
            ImageTexture mark = ChromeIcons.Radio(icon.Contains("_checked", StringComparison.Ordinal) && !icon.Contains("unchecked", StringComparison.Ordinal));
            theme.PutIcon(icon, "PopupMenu", mark);
            theme.PutIcon(icon, "CheckBox", mark);
        }

        theme.PutStylebox("hover", "PopupMenu", Box(ChromeColors.ButtonHover, ChromeColors.ButtonHover, 2, 0));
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

    /// <summary>Makes the bordered panel box that dialogs, menus and strips share.</summary>
    /// <remarks>
    /// <para>Purpose: The panel color, a one pixel border and rounded corners, which about twenty screens built by hand. Only what a caller gives is set beyond that: the margins, the shadow, another border or another fill. A margin that is not given stays at the box's own default, because setting it to 0 would change the layout.</para>
    /// <para>When to use: For the frame of a dialog, a menu, a popover or a strip.</para>
    /// <para>Expected outcome: A new box that the caller may change further.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="margins">The room inside the border, or null to leave the box's default.</param>
    /// <param name="shadow">The drop shadow, or null for none.</param>
    /// <param name="border">The border color, or null for the usual one.</param>
    /// <param name="background">The fill color, or null for the panel color.</param>
    /// <param name="corners">The corners that are rounded, by <see cref="ChromeMetrics.PanelRadius"/>.</param>
    public static StyleBoxFlat PanelBox(PanelMargins? margins = null, PanelShadow? shadow = null, RgbColor? border = null, RgbColor? background = null, PanelCorners corners = PanelCorners.All)
    {
        var box = new StyleBoxFlat { BgColor = ToColor(background ?? ChromeColors.Panel), BorderColor = ToColor(border ?? ChromeColors.Border) };
        if (margins is { } room)
        {
            box.ContentMarginLeft = room.Left;
            box.ContentMarginRight = room.Right;
            box.ContentMarginTop = room.Top;
            box.ContentMarginBottom = room.Bottom;
        }

        if (shadow is { } cast)
        {
            box.ShadowColor = cast.Color;
            box.ShadowSize = cast.Size;
            box.ShadowOffset = cast.Offset;
        }

        box.SetBorderWidthAll(1);
        box.CornerRadiusTopLeft = Radius(PanelCorners.TopLeft);
        box.CornerRadiusTopRight = Radius(PanelCorners.TopRight);
        box.CornerRadiusBottomRight = Radius(PanelCorners.BottomRight);
        box.CornerRadiusBottomLeft = Radius(PanelCorners.BottomLeft);
        return box;

        int Radius(PanelCorners corner) => corners.HasFlag(corner) ? ChromeMetrics.PanelRadius : 0;
    }

    /// <summary>Gives one style box to several states of a control.</summary>
    /// <remarks>
    /// <para>Purpose: A button, a tab or a row looks the same in several states, so the same box is set for each.</para>
    /// <para>When to use: In place of a loop over state names that calls <c>AddThemeStyleboxOverride</c> with one box.</para>
    /// <para>Expected outcome: Each named state of the control uses the box, in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <param name="box">The box that each state uses.</param>
    /// <param name="states">The names of the states, such as "normal" and "hover".</param>
    public static void SetBoxes(Control control, StyleBox box, params string[] states)
    {
        foreach (string state in states)
        {
            control.OverrideStylebox(state, box);
        }
    }

    /// <summary>Gives a button the padded face and hover boxes of a dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's dialog buttons have a button face with room at the sides, and a lighter one when hovered or pressed.</para>
    /// <para>When to use: In place of the loops that set <see cref="PaddedButtonBox"/> on the four states.</para>
    /// <para>Expected outcome: The normal and focus states have the face box, and the hover and pressed states the hover box, each state with a box of its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    /// <param name="horizontal">The room at the sides.</param>
    /// <param name="vertical">The room above and below.</param>
    public static void PaddedButton(Button button, int horizontal, int vertical)
    {
        foreach (string state in new[] { "normal", "focus" })
        {
            button.OverrideStylebox(state, PaddedButtonBox(ChromeColors.ButtonFace, horizontal, vertical));
        }

        foreach (string state in new[] { "hover", "pressed" })
        {
            button.OverrideStylebox(state, PaddedButtonBox(ChromeColors.ButtonHover, horizontal, vertical));
        }
    }
}

/// <summary>The room inside a panel's border.</summary>
/// <remarks>
/// <para>Purpose: Names the four content margins that <see cref="ChromeTheme.PanelBox"/> sets together.</para>
/// <para>When to use: Pass it to <see cref="ChromeTheme.PanelBox"/> when the panel needs its own margins.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Left">The room on the left.</param>
/// <param name="Right">The room on the right.</param>
/// <param name="Top">The room above.</param>
/// <param name="Bottom">The room below.</param>
internal readonly record struct PanelMargins(float Left, float Right, float Top, float Bottom)
{
    /// <summary>Gives the same room on all four sides.</summary>
    /// <remarks>
    /// <para>Purpose: A panel that pads every side alike, as <c>SetContentMarginAll</c> does.</para>
    /// <para>When to use: When all four margins are equal.</para>
    /// <para>Expected outcome: Four equal margins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="room">The room on each side.</param>
    public static PanelMargins All(float room) => new(room, room, room, room);
}

/// <summary>The drop shadow of a panel.</summary>
/// <remarks>
/// <para>Purpose: Names the three shadow fields that <see cref="ChromeTheme.PanelBox"/> sets together.</para>
/// <para>When to use: Pass it to <see cref="ChromeTheme.PanelBox"/> for a panel that floats above others.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Color">The shadow color.</param>
/// <param name="Size">The shadow size in pixels.</param>
/// <param name="Offset">How far the shadow is moved.</param>
internal readonly record struct PanelShadow(Color Color, int Size, Vector2 Offset);
