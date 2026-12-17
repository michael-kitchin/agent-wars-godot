using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The console's Build tab.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="BuildTabModel"/>: an intro sentence, the summary of production, credits, upkeep and reserved credits with the five cap meters, the filter row, a scrolling list of <see cref="BuildQueueCard"/> and a footer with "Edit selected together". It decides nothing: every press leaves as an event.</para>
/// <para>When to use: The console frame owns one and shows it while the Build tab is open.</para>
/// <para>Expected outcome: The list is rebuilt on each <see cref="Show"/> and keeps its scroll place.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BuildTab : VBoxContainer
{
    /// <summary>The intro sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player what the tab is for and what a click on a card does.</para>
    /// <para>When to use: As the first line of the tab, under the header.</para>
    /// <para>Expected outcome: The fixed sentence of board 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Intro = "Every queue you own, in one place. Click a row to fly the camera there and open its build popup.";

    /// <summary>The summary block.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the production, credits, upkeep and reserved readouts and the five cap meters.</para>
    /// <para>When to use: Filled again on each draw from the model's summary.</para>
    /// <para>Expected outcome: A column whose children are rebuilt on each draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly VBoxContainer _summary = new() { Name = "BuildSummary" };

    /// <summary>The filter row.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one button for each filter (<see cref="FilterButtons"/>), with its count.</para>
    /// <para>When to use: Filled again on each draw.</para>
    /// <para>Expected outcome: A row with the chosen filter outlined.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HBoxContainer _filters = new() { Name = "BuildFilters" };

    /// <summary>The cards' column.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one card for each row that the chosen filter shows.</para>
    /// <para>When to use: Filled again on each draw.</para>
    /// <para>Expected outcome: A column of cards in the model's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly VBoxContainer _cards = new() { Name = "BuildCards", SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The scroll that holds the cards.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a long list of cards scroll without growing the console.</para>
    /// <para>When to use: Hidden while the muted line stands in for an empty list.</para>
    /// <para>Expected outcome: A vertical scroll whose place is kept across draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The empty text.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in for the cards when the seat holds no hexes or the filter shows none.</para>
    /// <para>When to use: Shown when the model gives a note.</para>
    /// <para>Expected outcome: A muted line with the model's note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Label _empty = new() { Name = "BuildEmpty", Visible = false, SizeFlagsVertical = SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Top };

    /// <summary>The Edit selected together button.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the multi-hex popup for the selected cards.</para>
    /// <para>When to use: Enabled with two or more selected cards and no playback.</para>
    /// <para>Expected outcome: A press raises the tab's together event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Button _together = new() { Text = "Edit selected together", Name = "EditTogether", FocusMode = FocusModeEnum.None };

    /// <summary>The note beside the button.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches Shift-click and counts the selected cards.</para>
    /// <para>When to use: Set on each draw from the state's footer note.</para>
    /// <para>Expected outcome: A muted label at the footer's right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Label _note = new() { Name = "BuildNote", SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalAlignment = HorizontalAlignment.Right };

    /// <summary>Raised when a card or a pill is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host decides what a press does.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<BuildTabPress>? Pressed;

    /// <summary>Raised when a filter button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host keeps the filter.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the filter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<BuildTabFilter>? FilterChosen;

    /// <summary>Raised when Edit selected together is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The host opens the multi-hex popup.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised for each press of the enabled button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? TogetherPressed;

    /// <summary>Builds the tab's fixed parts.</summary>
    /// <remarks>
    /// <para>Purpose: The intro, the summary and filter slots, the scroll and the footer.</para>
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
        _summary.AddThemeConstantOverride("separation", 8);
        AddChild(_summary);
        _filters.AddThemeConstantOverride("separation", 6);
        AddChild(_filters);
        _cards.AddThemeConstantOverride("separation", 8);
        _scroll.AddChild(_cards);
        AddChild(_scroll);
        _empty.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        AddChild(_empty);
        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 10);
        _together.Pressed += () => TogetherPressed?.Invoke();
        _note.AddThemeFontSizeOverride("font_size", 12);
        _note.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        footer.AddChild(_together);
        footer.AddChild(_note);
        AddChild(footer);
    }

    /// <summary>Draws a model.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the summary, the filters and the cards, and keeps the scroll place.</para>
    /// <para>When to use: After each view, press and change of the playback.</para>
    /// <para>Expected outcome: The tab shows the filter's rows, or the muted line for a seat with no hexes or a filter that matches none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="state">The tab's choices.</param>
    /// <param name="playing">Whether a turn plays back.</param>
    public void Show(BuildTabModel model, BuildTabState state, bool playing)
    {
        int place = _scroll.ScrollVertical;
        Clear(_summary);
        Clear(_filters);
        Clear(_cards);
        FillSummary(model.Summary);
        foreach (BuildTabFilter filter in Enum.GetValues<BuildTabFilter>())
        {
            Button button = FilterButtons.Make($"{filter} {model.Count(filter)}", filter == state.Filter);
            button.Pressed += () => FilterChosen?.Invoke(filter);
            _filters.AddChild(button);
        }

        HashSet<AgentWars.Core.Geometry.HexCell> selected = [.. state.Selected];
        foreach (BuildTabRow row in model.Shown(state.Filter))
        {
            BuildQueueCard card = BuildQueueCard.Build(row, selected.Contains(row.Cell), playing);
            card.Pressed += press => Pressed?.Invoke(press);
            _cards.AddChild(card);
        }

        string? note = model.Note(state.Filter);
        _empty.Text = note ?? string.Empty;
        _empty.Visible = note is not null;
        _scroll.Visible = note is null;
        _together.Disabled = !state.CanEditTogether || playing;
        _note.Text = state.FooterNote;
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

    /// <summary>Fills the summary block.</summary>
    /// <remarks>
    /// <para>Purpose: Four readouts with captions, then "Fielded against caps" and the five meters.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The block shows the summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    private void FillSummary(BuildTabSummary summary)
    {
        var readouts = new HBoxContainer();
        readouts.AddThemeConstantOverride("separation", 12);
        foreach ((string value, string caption) in new[] { (summary.ProductionText, "PRODUCTION"), (summary.CreditsText, "CREDITS"), (summary.UpkeepText, "UPKEEP"), (summary.ReservedText, "RESERVED") })
        {
            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation", -4);
            var number = new Label { Text = value };
            number.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            number.AddThemeFontSizeOverride("font_size", 14);
            var name = new Label { Text = caption };
            name.AddThemeFontSizeOverride("font_size", 9);
            name.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            column.AddChild(number);
            column.AddChild(name);
            readouts.AddChild(column);
        }

        _summary.AddChild(readouts);
        var heading = new Label { Text = "FIELDED AGAINST CAPS" };
        heading.AddThemeFontSizeOverride("font_size", 10);
        heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        heading.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _summary.AddChild(heading);
        var meters = new HBoxContainer();
        meters.AddThemeConstantOverride("separation", 8);
        foreach (CapMeter meter in summary.Caps)
        {
            Color color = meter.IsFull ? BuildQueueCard.Warning : ChromeTheme.ToColor(ChromeColors.Accent);
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", 0);
            var number = new Label { Text = $"{meter.Fielded}/{meter.Cap}" };
            number.AddThemeFontSizeOverride("font_size", 11);
            number.AddThemeColorOverride("font_color", color);
            var name = new Label { Text = meter.Label };
            name.AddThemeFontSizeOverride("font_size", 10);
            name.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            column.AddChild(name);
            column.AddChild(number);
            column.AddChild(ThinBar.Make(meter.Cap > 0 ? (double)meter.Fielded / meter.Cap : 0, color));
            meters.AddChild(column);
        }

        _summary.AddChild(meters);
    }
}
