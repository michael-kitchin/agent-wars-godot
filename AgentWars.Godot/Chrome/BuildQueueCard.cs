using AgentWars.Presentation.Build;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>One card of the Build tab: a hex with its queue.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="BuildTabRow"/>: the name, code and production, one chip for each queue entry, the Keep building pill, a progress bar and the status. It decides nothing: a press on the card and a press on the pill leave as two kinds of <see cref="BuildTabPress"/>.</para>
/// <para>When to use: One for each row, made by <see cref="BuildTab"/>.</para>
/// <para>Expected outcome: Every control but the pill lets mouse presses through, so a press anywhere else reaches the card. A selected card has a gold border.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BuildQueueCard : PanelContainer
{
    /// <summary>The color of the warning text and a full meter.</summary>
    /// <remarks>
    /// <para>Purpose: One amber marks every warning in the Build tab, so a paused queue and a full cap read alike.</para>
    /// <para>When to use: For the pause note on a card and for a full meter in the summary.</para>
    /// <para>Expected outcome: The existing Combat amber of the chrome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly Color Warning = ChromeTheme.ToColor(ChromeColors.Combat);

    /// <summary>Raised when the card or its pill is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The tab passes it on.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the kind of press, the hex and Shift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<BuildTabPress>? Pressed;

    /// <summary>Builds the card of a row.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the three lines of the design.</para>
    /// <para>When to use: When the tab shows its rows.</para>
    /// <para>Expected outcome: A card for the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="selected">Whether the card is selected.</param>
    /// <param name="playing">Whether a turn plays back, which disables the pill.</param>
    public static BuildQueueCard Build(BuildTabRow row, bool selected, bool playing)
    {
        var card = new BuildQueueCard { Name = "BuildCard" + row.Code, MouseFilter = MouseFilterEnum.Stop };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(selected ? ChromeColors.Selection : ChromeColors.Divider), ContentMarginLeft = 10f, ContentMarginRight = 10f, ContentMarginTop = 8f, ContentMarginBottom = 8f };
        box.SetBorderWidthAll(selected ? 2 : 1);
        box.SetCornerRadiusAll(6);
        card.AddThemeStyleboxOverride("panel", box);
        card.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press)
            {
                card.Pressed?.Invoke(new BuildTabPress(BuildTabPressKind.Row, row.Cell, press.ShiftPressed));
            }
        };
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 5);
        column.AddChild(FirstLine(row));
        if (row.IsBuildHex)
        {
            column.AddChild(SecondLine(card, row, playing));
            column.AddChild(ThirdLine(row));
        }
        else
        {
            column.AddChild(Status(row));
        }

        card.AddChild(column);
        return card;
    }

    /// <summary>Makes a label that lets presses through.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the card's lines.</para>
    /// <para>When to use: By the line builders.</para>
    /// <para>Expected outcome: A label of the given size and color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="size">The font size.</param>
    /// <param name="color">The color.</param>
    /// <param name="semibold">Whether the font is semibold.</param>
    private static Label Text(string text, int size, RgbColor color, bool semibold = false)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(color));
        if (semibold)
        {
            label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        return label;
    }

    /// <summary>Makes the first line: the name, the code and the production.</summary>
    /// <remarks>
    /// <para>Purpose: "Chicago (C4)" at the left and the popup's production text at the right. With no name the code stands alone.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: One row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static HBoxContainer FirstLine(BuildTabRow row)
    {
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 5);
        if (row.Name is { } name)
        {
            Label title = Text(name, 14, ChromeColors.Text, true);
            title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            title.CustomMinimumSize = new Vector2(40f, 0f);
            line.AddChild(title);
            line.AddChild(Text($"({row.Code})", 12, ChromeColors.MutedText));
        }
        else
        {
            line.AddChild(Text(row.Code, 14, ChromeColors.Text, true));
            line.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        }

        line.AddChild(Text(row.ProductionText, 12, ChromeColors.MutedText));
        return line;
    }

    /// <summary>Makes the second line: the chips and the Keep building pill.</summary>
    /// <remarks>
    /// <para>Purpose: One outlined chip for each queue entry, wrapping onto more lines so a long queue never widens the console, and the pill at the right.</para>
    /// <para>When to use: By <see cref="Build"/> for a build hex.</para>
    /// <para>Expected outcome: One row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="card">The card, which hears the pill's press.</param>
    /// <param name="row">The row.</param>
    /// <param name="playing">Whether a turn plays back.</param>
    private static HBoxContainer SecondLine(BuildQueueCard card, BuildTabRow row, bool playing)
    {
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 5);
        var chips = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(40f, 0f) };
        chips.AddThemeConstantOverride("h_separation", 5);
        chips.AddThemeConstantOverride("v_separation", 4);
        foreach (string chip in row.Chips)
        {
            var holder = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
            var outline = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 1f, ContentMarginBottom = 1f };
            outline.SetBorderWidthAll(1);
            outline.SetCornerRadiusAll(10);
            holder.AddThemeStyleboxOverride("panel", outline);
            holder.AddChild(Text(chip, 12, ChromeColors.Text));
            chips.AddChild(holder);
        }

        line.AddChild(chips);
        var pill = new Button { Text = BuildPopupTexts.KeepLabel, Name = "KeepPill", FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop, Disabled = !row.KeepEnabled || playing, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var look = new StyleBoxFlat { BgColor = row.KeepBuilding ? ChromeTheme.ToColor(ChromeColors.ButtonFace) : Colors.Transparent, BorderColor = ChromeTheme.ToColor(row.KeepBuilding ? ChromeColors.ButtonBorder : ChromeColors.Border), ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 1f, ContentMarginBottom = 1f };
        look.SetBorderWidthAll(1);
        look.SetCornerRadiusAll(10);
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled" })
        {
            pill.AddThemeStyleboxOverride(state, look);
        }

        pill.AddThemeFontSizeOverride("font_size", 11);
        pill.AddThemeColorOverride("font_color", ChromeTheme.ToColor(row.KeepBuilding ? ChromeColors.Text : ChromeColors.MutedText));
        pill.AddThemeColorOverride("font_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        pill.Pressed += () => card.Pressed?.Invoke(new BuildTabPress(BuildTabPressKind.Keep, row.Cell, false));
        line.AddChild(pill);
        return line;
    }

    /// <summary>Makes the third line: the progress bar and the status.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how far the next item is and when it comes, or why the queue is paused.</para>
    /// <para>When to use: By <see cref="Build"/> for a build hex.</para>
    /// <para>Expected outcome: One row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static HBoxContainer ThirdLine(BuildTabRow row)
    {
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 10);
        line.AddChild(ThinBar.Make(row.Progress, ChromeTheme.ToColor(ChromeColors.Accent)));
        line.AddChild(Status(row));
        return line;
    }

    /// <summary>Makes the status label.</summary>
    /// <remarks>
    /// <para>Purpose: The pause note shows in the warning color, and other statuses are muted.</para>
    /// <para>When to use: By the line builders.</para>
    /// <para>Expected outcome: One label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static Label Status(BuildTabRow row)
    {
        Label status = Text(row.StatusText, 12, ChromeColors.MutedText);
        if (row.IsWarning)
        {
            status.AddThemeColorOverride("font_color", Warning);
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            status.CustomMinimumSize = new Vector2(150f, 0f);
        }

        status.HorizontalAlignment = HorizontalAlignment.Right;
        return status;
    }
}
