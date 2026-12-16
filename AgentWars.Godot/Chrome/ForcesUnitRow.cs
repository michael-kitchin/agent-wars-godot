using AgentWars.Presentation.Forces;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>One unit's row on the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="ForcesTabRow"/>: the origin flag, the name with a "¤ merc" tag for a mercenary, the hex code and the status, with Idle in the warning color. A selected unit's row has a 12% gold ground. It decides nothing: a press leaves as an event.</para>
/// <para>When to use: One for each unit, made by <see cref="ForcesTab"/>.</para>
/// <para>Expected outcome: Every child lets presses through, so a press anywhere on the row reaches it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ForcesUnitRow : PanelContainer
{
    /// <summary>Raised when the row is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host selects the unit and glides the camera to it.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row and whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ForcesTabRow, bool>? Pressed;

    /// <summary>Builds the row of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the flag, the name, the hex code and the status.</para>
    /// <para>When to use: When the tab shows its groups.</para>
    /// <para>Expected outcome: A row for the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="selected">Whether the unit is selected on the map.</param>
    public static ForcesUnitRow Build(ForcesTabRow row, FlagAtlas atlas, bool selected)
    {
        var panel = new ForcesUnitRow { Name = "ForcesRow", MouseFilter = MouseFilterEnum.Stop };
        Color gold = ChromeTheme.ToColor(ChromeColors.Selection);
        var box = new StyleBoxFlat { BgColor = selected ? gold with { A = 0.12f } : Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthBottom = 1, ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 5f, ContentMarginBottom = 5f };
        box.SetCornerRadiusAll(selected ? 3 : 0);
        panel.AddThemeStyleboxOverride("panel", box);
        panel.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press)
            {
                panel.Pressed?.Invoke(row, press.ShiftPressed);
            }
        };
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 8);
        var flag = new OriginFlag();
        flag.Show(atlas, row.OriginCode);
        flag.MouseFilter = MouseFilterEnum.Ignore;
        flag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(flag);
        var names = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        names.AddThemeConstantOverride("separation", -6);
        Label name = Text(row.Name, 13, ChromeColors.Text, true);
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        names.AddChild(name);
        if (row.IsMercenary)
        {
            names.AddChild(Text("¤ merc", 10, ChromeColors.MutedText));
        }

        line.AddChild(names);
        line.AddChild(Text(row.Code, 12, ChromeColors.MutedText));
        Label status = Text(row.Status.Text, 12, row.Status.Kind == UnitStatusKind.Idle ? ChromeColors.Combat : ChromeColors.MutedText);
        status.HorizontalAlignment = HorizontalAlignment.Right;
        status.CustomMinimumSize = new Vector2(96f, 0f);
        status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        line.AddChild(status);
        panel.AddChild(line);
        return panel;
    }

    /// <summary>Makes a label that lets presses through.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the row's builder.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A label of the size and color.</para>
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
}
