using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Godot.Replay;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The small builders that the new-game screen's rows and sections share.</summary>
/// <remarks>
/// <para>Purpose: Keeps the header, section, tab and button builders out of <see cref="LobbyScreen"/>, so the screen has room for the screens that come after it.</para>
/// <para>When to use: <see cref="LobbyScreen"/> and <see cref="LobbySideRow"/> call them while they render.</para>
/// <para>Expected outcome: Each method returns a new control, and none holds state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyParts
{
    /// <summary>Makes a plus sign and words that sit side by side in the middle of a button.</summary>
    /// <remarks>
    /// <para>Purpose: A Godot button puts its icon at the left edge when its text is centered, but the reference's "Add another opponent" has the plus sign right beside its words, 6 px apart.</para>
    /// <para>When to use: As a child of a button with no text of its own.</para>
    /// <para>Expected outcome: A centered row that takes no clicks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The icon.</param>
    /// <param name="text">The words, 12.5 px.</param>
    /// <param name="enabled">Whether the button works, which sets the color.</param>
    internal static CenterContainer IconAndText(Texture2D icon, string text, bool enabled)
    {
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        Color color = ChromeTheme.ToColor(enabled ? ChromeColors.Text : ChromeColors.DisabledText);
        row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(14f, 14f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, Modulate = color, MouseFilter = Control.MouseFilterEnum.Ignore });
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 13);
        label.AddThemeColorOverride("font_color", color);
        row.AddChild(label);
        center.AddChild(row);
        return center;
    }

    /// <summary>Makes the header.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's 50 px bar with a 32 px column at its left that folds the panel, the sentence that says what Start does, and a line under it. Folded, Start takes the place of the sentence.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A box 50 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence.</param>
    /// <param name="foldable">Whether the chevron shows.</param>
    /// <param name="collapsed">Whether the panel is folded.</param>
    /// <param name="toggle">What the chevron does.</param>
    /// <param name="start">The Start button that shows instead of the sentence while folded, or null.</param>
    /// <param name="close">What the close button does, or null for no close button.</param>
    internal static VBoxContainer Header(string text, bool foldable, bool collapsed, Action toggle, Button? start, Action? close = null) => Header(TitleLabel(text), foldable, collapsed, toggle, start, close);

    /// <summary>Makes the sentence label of a header.</summary>
    /// <remarks>
    /// <para>Purpose: The header's sentence, in its size and weight.</para>
    /// <para>When to use: By <see cref="Header(string, bool, bool, Action, Button?, Action?)"/> and by callers that put a flag before the sentence.</para>
    /// <para>Expected outcome: A label that fills the bar and trims with an ellipsis.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence.</param>
    internal static Label TitleLabel(string text)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        return label;
    }

    /// <summary>Makes the header bar around a title control.</summary>
    /// <remarks>
    /// <para>Purpose: The same bar as the sentence form, for a title that is more than a label.</para>
    /// <para>When to use: By the sentence form and by callers that draw a flag in the title.</para>
    /// <para>Expected outcome: A box 50 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title control, which fills the bar.</param>
    /// <param name="foldable">Whether the chevron shows.</param>
    /// <param name="collapsed">Whether the panel is folded.</param>
    /// <param name="toggle">What the chevron does.</param>
    /// <param name="start">The Start button that shows instead of the title while folded, or null.</param>
    /// <param name="close">What the close button does, or null for no close button.</param>
    internal static VBoxContainer Header(Control title, bool foldable, bool collapsed, Action toggle, Button? start, Action? close = null)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        var bar = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 49f) };
        bar.AddThemeConstantOverride("separation", 0);
        if (foldable)
        {
            var chevron = new Button { Icon = collapsed ? ChromeIcons.ChevronDown : ChromeIcons.ChevronUp, CustomMinimumSize = new Vector2(32f, 0f), FocusMode = Control.FocusModeEnum.None, IconAlignment = HorizontalAlignment.Center, ExpandIcon = false, Name = "FoldButton" };
            foreach (string state in new[] { "normal", "pressed", "disabled", "focus" })
            {
                chevron.AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthRight = 1 });
            }

            foreach (string state in new[] { "hover", "hover_pressed" })
            {
                chevron.AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Raised), BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthRight = 1 });
            }

            chevron.SetTip(ControlTips.NewGameFold(!collapsed));
            chevron.Pressed += toggle;
            bar.AddChild(chevron);
        }

        if (start is not null)
        {
            var margin = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            foreach (string side in new[] { "left", "right", "top", "bottom" })
            {
                margin.AddThemeConstantOverride($"margin_{side}", 6);
            }

            margin.AddChild(start);
            bar.AddChild(margin);
        }
        else
        {
            var margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", foldable ? 10 : 16);
            margin.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            margin.AddChild(title);
            bar.AddChild(margin);
        }

        if (close is not null)
        {
            var cross = new Button { Icon = ChromeIcons.Cross, Flat = true, FocusMode = Control.FocusModeEnum.None, Name = "CloseButton", CustomMinimumSize = new Vector2(34f, 0f) };
            cross.SetTip("Return to the match.");
            cross.Pressed += close;
            bar.AddChild(cross);
        }

        box.AddChild(bar);
        if (!collapsed)
        {
            box.AddChild(Rule());
        }

        return box;
    }

    /// <summary>Makes a section with its small caps title.</summary>
    /// <remarks>
    /// <para>Purpose: MAP and SIDES, in the reference's muted caps.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A box that holds the title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title.</param>
    /// <param name="separation">The space between the section's lines, which the title's own space makes up to 10 px.</param>
    internal static VBoxContainer Section(string title, int separation = 0)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", separation);
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        box.AddChild(label);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 10f - separation) });
        return box;
    }

    /// <summary>Puts 16 px of space around a section.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's panel sections have 14 px above, 16 px below and 18 px at the sides.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A margin around the box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The section.</param>
    internal static MarginContainer Padded(Control inner)
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 18);
        margin.AddThemeConstantOverride("margin_right", 18);
        margin.AddThemeConstantOverride("margin_top", 14);
        margin.AddThemeConstantOverride("margin_bottom", 16);
        margin.AddChild(inner);
        return margin;
    }

    /// <summary>Makes a one pixel rule.</summary>
    /// <remarks>
    /// <para>Purpose: The line between the header and the sections.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A line in the border color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static ColorRect Rule() => new() { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider) };

    /// <summary>Makes a muted 12 px line.</summary>
    /// <remarks>
    /// <para>Purpose: The sides caption.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    internal static Label Muted(string text)
    {
        Label label = MutedBody(text);
        label.AddThemeFontSizeOverride("font_size", 12);
        return label;
    }

    /// <summary>Makes a muted line at the body's size.</summary>
    /// <remarks>
    /// <para>Purpose: The reference mutes the result's date line without shrinking it.</para>
    /// <para>When to use: For the date line of a result.</para>
    /// <para>Expected outcome: A label in the muted color and the theme's font size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    internal static Label MutedBody(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Makes one tab.</summary>
    /// <remarks>
    /// <para>Purpose: 12 px text, dimmed teal when off and teal with a light edge when on, as the reference's tab bars.</para>
    /// <para>When to use: By <see cref="AddTabs"/>.</para>
    /// <para>Expected outcome: A button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label.</param>
    /// <param name="on">Whether the tab is chosen.</param>
    /// <param name="enabled">Whether it can be chosen.</param>
    /// <param name="action">What choosing does.</param>
    internal static Button Tab(string text, bool on, bool enabled, Action action)
    {
        var button = new Button { Text = text, Disabled = !enabled, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(110f, 30f) };
        button.AddThemeFontSizeOverride("font_size", 13);
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
        {
            var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(on ? ChromeColors.ButtonFace : ChromeColors.ButtonDisabled), BorderColor = ChromeTheme.ToColor(on ? ChromeColors.Accent : ChromeColors.Divider), BorderWidthBottom = on ? 2 : 0, ContentMarginLeft = 10f, ContentMarginRight = 10f };
            box.SetBorderWidthAll(on ? 1 : 0);
            button.AddThemeStyleboxOverride(state, box);
        }

        if (on)
        {
            button.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        button.Pressed += action;
        return button;
    }

    /// <summary>Makes a button.</summary>
    /// <remarks>
    /// <para>Purpose: One line for each button of the screen.</para>
    /// <para>When to use: By the methods that build rows.</para>
    /// <para>Expected outcome: A button that runs the action when pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label.</param>
    /// <param name="enabled">Whether the button works.</param>
    /// <param name="action">What it does.</param>
    internal static Button Action(string text, bool enabled, Action action)
    {
        var button = new Button { Text = text, Disabled = !enabled };
        button.Pressed += action;
        return button;
    }

    /// <summary>Builds the footer with the button that starts the match.</summary>
    /// <remarks>
    /// <para>Purpose: The footer is the same on the plain screen and on the result screen, and only the button's words change.</para>
    /// <para>When to use: Each time the screen renders its body.</para>
    /// <para>Expected outcome: A padded footer with a full-width, semibold button that is disabled when the match cannot start, and tipped with the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices.</param>
    /// <param name="text">The button's words.</param>
    /// <param name="start">What to do when it is pressed.</param>
    internal static MarginContainer Footer(AgentWars.Presentation.Lobby.LobbyModel model, string text, Action start)
    {
        var footer = new VBoxContainer();
        Button button = Action(text, model.CanStart, start);
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        button.CustomMinimumSize = new Vector2(0f, 42f);
        button.SetTip(model.StartBlockedReason ?? AgentWars.Presentation.Tooltips.ControlTips.Text(AgentWars.Presentation.Tooltips.ControlTipKind.StartGame));
        button.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        footer.AddChild(button);
        return Padded(footer);
    }
}
