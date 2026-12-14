using System.Collections.Immutable;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Orders tab's list of queued orders.</summary>
/// <remarks>
/// <para>Purpose: Draws <see cref="OrderRows"/> as the reference's Orders tab does: a heading with a count for each of the four groups, "None" under an empty group, and for each order a row of two lines (the origin flag and the unit's name, then its detail "→ code · distance · note") with a 24 px cancel control. A row whose unit is selected has a 12% gold ground and a gold dot. A press on the row selects its unit. It decides nothing: presses leave as events.</para>
/// <para>When to use: The console frame holds one and calls <see cref="Show"/> when the orders change.</para>
/// <para>Expected outcome: Every group shows, with "None" when it is empty. The list is built again only when its content differs from what it shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class OrdersTab : VBoxContainer
{
    /// <summary>A text that identifies what the list shows, so equal content is not built again.</summary>
    private string? _key;

    /// <summary>Raised when a row is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome selects the row's unit.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the unit and whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitId, bool>? RowPressed;

    /// <summary>Raised when a row's cancel control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The order input cancels the march or drops the draft.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<OrderRow>? CancelPressed;

    /// <summary>The seven-pixel gold of a selected row, the same as the map's selection color.</summary>
    private static readonly Color SelectionGold = ChromeTheme.ToColor(ChromeColors.Selection);

    /// <summary>The heading font: 11 px semibold with the reference's letter spacing.</summary>
    private static readonly FontVariation HeadingFont = new() { BaseFont = ChromeTheme.SemiBold, SpacingGlyph = 1 };

    /// <summary>Shows the groups of order rows.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the headings and rows, unless the content is the same as before.</para>
    /// <para>When to use: After each view, each change of the drafts and each change of the selection.</para>
    /// <para>Expected outcome: The list matches the groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The groups from <see cref="OrderRows.Of"/>.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="selected">The units that are selected.</param>
    public void Show(ImmutableArray<ImmutableArray<OrderRow>> groups, FlagAtlas atlas, UnitSelection selected)
    {
        string key = string.Join('|', groups.SelectMany(rows => rows).Select(row => $"{row.Group}:{row.Unit}:{row.Detail}:{row.IsDraft}:{selected.Contains(row.Unit)}"));
        if (string.Equals(key, _key, StringComparison.Ordinal))
        {
            return;
        }

        _key = key;
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        AddThemeConstantOverride("separation", 15);
        for (int index = 0; index < groups.Length; index++)
        {
            var group = new VBoxContainer();
            group.AddThemeConstantOverride("separation", 0);
            group.AddChild(HeadingOf((OrderGroup)index, groups[index].Length));
            if (groups[index].IsEmpty)
            {
                var none = new Label { Text = "None" };
                none.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
                none.AddThemeConstantOverride("line_spacing", 0);
                group.AddChild(none);
            }

            foreach (OrderRow row in groups[index])
            {
                group.AddChild(RowOf(row, atlas, selected.Contains(row.Unit)));
            }

            AddChild(group);
        }
    }

    /// <summary>Builds the heading of a group.</summary>
    /// <remarks>
    /// <para>Purpose: The name in capitals, 11 px, semibold and muted, then the count in the text color 6 px after it, with 6 px under the heading.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A line of two labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="group">The group.</param>
    /// <param name="count">How many rows it has.</param>
    private static MarginContainer HeadingOf(OrderGroup group, int count)
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 9);
        var name = new Label { Text = OrderRows.HeadingOf(group).ToUpperInvariant() };
        name.AddThemeFontOverride("font", HeadingFont);
        name.AddThemeFontSizeOverride("font_size", 11);
        name.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        var number = new Label { Text = count.ToString(System.Globalization.CultureInfo.InvariantCulture) };
        number.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        number.AddThemeFontSizeOverride("font_size", 11);
        line.AddChild(name);
        line.AddChild(number);
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_bottom", 7);
        margin.AddChild(line);
        return margin;
    }

    /// <summary>Builds the row of one order.</summary>
    /// <remarks>
    /// <para>Purpose: A panel with 6 px above and below, 8 px at the sides and a divider under it. Two lines at the left: the flag and the name at 13 px, the detail at 12 px muted. The cancel control, 24 px square with a 3 px corner, sits at the right, and a selected row has a gold dot before it.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: One row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="isSelected">Whether the row's unit is selected.</param>
    private PanelContainer RowOf(OrderRow row, FlagAtlas atlas, bool isSelected)
    {
        var panel = new PanelContainer { Name = "Order", MouseFilter = MouseFilterEnum.Stop, TooltipText = $"{row.UnitName} {row.Detail}" };
        var box = new StyleBoxFlat { BgColor = isSelected ? SelectionGold with { A = 0.12f } : Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthBottom = 1, ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 6f, ContentMarginBottom = 6f };
        box.SetCornerRadiusAll(isSelected ? 3 : 0);
        panel.AddThemeStyleboxOverride("panel", box);
        panel.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press)
            {
                RowPressed?.Invoke(row.Unit, press.ShiftPressed);
            }
        };
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 8);
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        text.AddThemeConstantOverride("separation", -6);
        var first = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        first.AddThemeConstantOverride("separation", 6);
        var flag = new OriginFlag();
        flag.Show(atlas, row.OriginCode);
        first.AddChild(flag);
        var unitName = new Label { Text = row.UnitName, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        unitName.AddThemeConstantOverride("line_spacing", 0);
        unitName.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        first.AddChild(unitName);
        text.AddChild(first);
        var detail = new Label { Text = row.Detail, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Ignore };
        detail.AddThemeFontSizeOverride("font_size", 12);
        detail.AddThemeConstantOverride("line_spacing", 0);
        detail.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        text.AddChild(detail);
        line.AddChild(text);
        if (isSelected)
        {
            line.AddChild(new GoldDot());
        }

        var cancel = new Button { Text = "\u00d7", FocusMode = FocusModeEnum.None, TooltipText = "Cancel this order", Name = "Cancel", CustomMinimumSize = new Vector2(24f, 24f), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var outline = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Border) };
        outline.SetBorderWidthAll(1);
        outline.SetCornerRadiusAll(3);
        cancel.AddThemeStyleboxOverride("normal", outline);
        cancel.AddThemeFontSizeOverride("font_size", 14);
        cancel.Pressed += () => CancelPressed?.Invoke(row);
        line.AddChild(cancel);
        panel.AddChild(line);
        return panel;
    }

    /// <summary>The 7 px dot that marks the row of a selected unit.</summary>
    private sealed partial class GoldDot : Control
    {
        public GoldDot()
        {
            CustomMinimumSize = new Vector2(7f, 7f);
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw() => DrawCircle(new Vector2(3.5f, 3.5f), 3.5f, SelectionGold);
    }
}
