using AgentWars.Core.Units;
using AgentWars.Presentation.Forces;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The console's Forces tab.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="ForcesTabModel"/>: an intro sentence, the filter row, a search field with a sort button, a scrolling list of groups by unit type with a row for each unit, and a footer with "Next idle unit". It decides nothing: every press leaves as an event.</para>
/// <para>When to use: The console frame owns one and shows it while the Forces tab is open.</para>
/// <para>Expected outcome: The list is rebuilt on each <see cref="Show"/> and keeps its scroll place. The search field is never rebuilt, so it keeps focus while the player types.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ForcesTab : VBoxContainer
{
    /// <summary>The intro sentence.</summary>
    private const string Intro = "Your order of battle. Click a unit to select it and fly the camera to it.";

    /// <summary>The filter row, which wraps onto a second line.</summary>
    private readonly HFlowContainer _filters = new() { Name = "ForcesFilters" };

    /// <summary>The search field.</summary>
    private readonly LineEdit _search = new() { Name = "ForcesSearch", PlaceholderText = "Find a unit or hex", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClearButtonEnabled = true };

    /// <summary>The sort button.</summary>
    private readonly OptionButton _sort = new() { Name = "ForcesSort", FocusMode = FocusModeEnum.None };

    /// <summary>The groups' column.</summary>
    private readonly VBoxContainer _groups = new() { Name = "ForcesGroups", SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The scroll that holds the groups.</summary>
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The empty text.</summary>
    private readonly Label _empty = new() { Name = "ForcesEmpty", Visible = false };

    /// <summary>The Next idle unit button.</summary>
    private readonly Button _next = new() { Text = "Next idle unit", Name = "NextIdle", FocusMode = FocusModeEnum.None };

    /// <summary>The note beside the button.</summary>
    private readonly Label _note = new() { Name = "ForcesNote", SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalAlignment = HorizontalAlignment.Right };

    /// <summary>Raised when a unit's row is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host selects the unit and glides the camera.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row and whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ForcesTabRow, bool>? RowPressed;

    /// <summary>Raised when a group's header is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host folds or unfolds the group.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the unit type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitType>? GroupToggled;

    /// <summary>Raised when a filter button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host keeps the filter.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the filter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ForcesFilter>? FilterChosen;

    /// <summary>Raised when the search text changes.</summary>
    /// <remarks>
    /// <para>Purpose: The host keeps the text.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? SearchChanged;

    /// <summary>Raised when a sort is chosen.</summary>
    /// <remarks>
    /// <para>Purpose: The host keeps the sort.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ForcesSort>? SortChosen;

    /// <summary>Raised when Next idle unit is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host picks the next idle unit.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised for each press of the enabled button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? NextIdlePressed;

    /// <summary>Builds the tab's fixed parts.</summary>
    /// <remarks>
    /// <para>Purpose: The intro, the filter slot, the search and sort row, the scroll and the footer.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: An empty tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 10);
        var intro = new Label { Text = Intro, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(100f, 0f) };
        intro.AddThemeFontSizeOverride("font_size", 12);
        intro.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        AddChild(intro);
        _filters.AddThemeConstantOverride("h_separation", 2);
        AddChild(_filters);
        var tools = new HBoxContainer();
        tools.AddThemeConstantOverride("separation", 6);
        _search.TextChanged += text => SearchChanged?.Invoke(text);
        tools.AddChild(_search);
        foreach (ForcesSort sort in Enum.GetValues<ForcesSort>())
        {
            _sort.AddItem($"Sort: {sort}", (int)sort);
        }

        _sort.ItemSelected += index => SortChosen?.Invoke((ForcesSort)(int)index);
        tools.AddChild(_sort);
        AddChild(tools);
        _groups.AddThemeConstantOverride("separation", 10);
        _scroll.AddChild(_groups);
        AddChild(_scroll);
        _empty.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        AddChild(_empty);
        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 10);
        _next.Pressed += () => NextIdlePressed?.Invoke();
        _note.AddThemeFontSizeOverride("font_size", 12);
        _note.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        footer.AddChild(_next);
        footer.AddChild(_note);
        AddChild(footer);
    }

    /// <summary>Draws a model.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the filters and the groups and keeps the scroll place. The search field's text is set only when it differs, so typing is not disturbed.</para>
    /// <para>When to use: After each view, each change of the drafts and each change of the selection or of the tab's choices.</para>
    /// <para>Expected outcome: The tab shows the groups, or the empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="state">The tab's choices.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="selection">The units selected on the map.</param>
    public void Show(ForcesTabModel model, ForcesTabState state, FlagAtlas atlas, UnitSelection selection)
    {
        int place = _scroll.ScrollVertical;
        Clear(_filters);
        Clear(_groups);
        foreach (ForcesFilter filter in Enum.GetValues<ForcesFilter>())
        {
            var button = new Button { Text = $"{filter} {model.Count(filter)}", ToggleMode = true, ButtonPressed = filter == state.Filter, FocusMode = FocusModeEnum.None, Flat = true };
            button.AddThemeFontSizeOverride("font_size", 12);
            button.Pressed += () => FilterChosen?.Invoke(filter);
            _filters.AddChild(button);
        }

        if (!string.Equals(_search.Text, state.Search, StringComparison.Ordinal))
        {
            _search.Text = state.Search;
        }

        _sort.Select((int)state.Sort);
        foreach (ForcesGroup group in model.Groups(state))
        {
            _groups.AddChild(GroupOf(group, state.Folded.Contains(group.Type), atlas, selection));
        }

        _empty.Text = ForcesTabModel.EmptyText;
        _empty.Visible = model.IsEmpty;
        _scroll.Visible = !model.IsEmpty;
        _next.Disabled = model.Idle.IsEmpty;
        _note.Text = model.IdleNote;
        Callable.From(() => _scroll.ScrollVertical = place).CallDeferred();
    }

    /// <summary>Removes and frees the children of a box.</summary>
    /// <remarks>
    /// <para>Purpose: A rebuild starts from nothing.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The box is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The box.</param>
    private static void Clear(Container box)
    {
        foreach (Node child in box.GetChildren())
        {
            box.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Builds one group.</summary>
    /// <remarks>
    /// <para>Purpose: A header with a chevron, the type's name and "{fielded} of {cap}", then the rows unless the group is folded.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: One column. A press on the header raises <see cref="GroupToggled"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="group">The group.</param>
    /// <param name="folded">Whether the group is folded.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="selection">The units selected on the map.</param>
    private VBoxContainer GroupOf(ForcesGroup group, bool folded, FlagAtlas atlas, UnitSelection selection)
    {
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 0);
        var header = new PanelContainer { Name = "ForcesHeader", MouseFilter = MouseFilterEnum.Stop };
        header.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthBottom = 1, ContentMarginTop = 4f, ContentMarginBottom = 4f });
        header.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                GroupToggled?.Invoke(group.Type);
            }
        };
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 6);
        line.AddChild(new TextureRect { Texture = folded ? ChromeIcons.ChevronUp : ChromeIcons.ChevronDown, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Ignore });
        var title = new Label { Text = group.Title.ToUpperInvariant(), SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.AddThemeFontSizeOverride("font_size", 11);
        var count = new Label { Text = group.CountText, MouseFilter = MouseFilterEnum.Ignore };
        count.AddThemeFontSizeOverride("font_size", 11);
        count.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        line.AddChild(title);
        line.AddChild(count);
        header.AddChild(line);
        column.AddChild(header);
        if (!folded)
        {
            foreach (ForcesTabRow row in group.Rows)
            {
                ForcesUnitRow unit = ForcesUnitRow.Build(row, atlas, selection.Contains(row.Unit));
                unit.Pressed += (pressed, shift) => RowPressed?.Invoke(pressed, shift);
                column.AddChild(unit);
            }
        }

        return column;
    }
}
