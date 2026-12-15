using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The console's Reports tab: what the toasts showed, newest first.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's Reports tab. It has a "Show reports from" choice, one entry for each report with its tag, kind and body, a disabled Replay button on a turn report, and a gold dot on entries filed since the player last left the tab. Nothing in the list reacts to a click.</para>
/// <para>When to use: Inside the console frame.</para>
/// <para>Expected outcome: A list that follows the log it was given.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReportsTab : VBoxContainer
{
    /// <summary>The choice of whose messages to show.</summary>
    private readonly OptionButton _filter = new() { Name = "ReportFilter", SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The words shown when nothing is listed.</summary>
    private readonly Label _empty = new() { Name = "ReportsEmpty", Text = "No reports yet this match." };

    /// <summary>The entries.</summary>
    private readonly VBoxContainer _list = new() { Name = "ReportList" };

    /// <summary>The log that is drawn.</summary>
    private ReportLog? _shown;

    /// <summary>The sides in the choice.</summary>
    private ImmutableArray<(SeatId Id, string Name)> _sides = [];

    /// <summary>Whether the choice is being rebuilt, so it does not report a change.</summary>
    private bool _filling;

    /// <summary>Raised when the player picks a side, or Everyone with null.</summary>
    public event Action<SeatId?>? FilterChosen;

    /// <summary>Builds the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the choice above the list.</para>
    /// <para>When to use: When the console is made.</para>
    /// <para>Expected outcome: An empty tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 8);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var label = new Label { Text = "Show reports from" };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        row.AddChild(label);
        row.AddChild(_filter);
        AddChild(row);
        _empty.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _empty.AddThemeFontSizeOverride("font_size", 12);
        AddChild(_empty);
        _list.AddThemeConstantOverride("separation", 0);
        AddChild(_list);
        _filter.ItemSelected += index =>
        {
            if (!_filling)
            {
                FilterChosen?.Invoke(index == 0 ? null : _sides[(int)index - 1].Id);
            }
        };
    }

    /// <summary>Draws the log.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the choice and the list when the log or the sides changed.</para>
    /// <para>When to use: When a report is filed, the filter changes, or the tab is opened or left.</para>
    /// <para>Expected outcome: One entry for each visible report, or the empty words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The log.</param>
    /// <param name="sides">Every side with its name.</param>
    /// <param name="atlas">The flag atlas.</param>
    public void Show(ReportLog log, ImmutableArray<(SeatId Id, string Name)> sides, FlagAtlas atlas)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(atlas);
        if (ReferenceEquals(log, _shown) && sides.SequenceEqual(_sides))
        {
            return;
        }

        if (!sides.SequenceEqual(_sides))
        {
            _sides = sides;
            _filling = true;
            _filter.Clear();
            _filter.AddItem("Everyone");
            foreach ((SeatId _, string name) in sides)
            {
                _filter.AddItem(name);
            }

            _filling = false;
        }

        _filling = true;
        _filter.Selected = log.Filter is { } chosen ? Math.Max(0, _sides.ToList().FindIndex(side => side.Id == chosen) + 1) : 0;
        _filling = false;
        _shown = log;
        foreach (Node child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }

        ReportEntry[] visible = [.. log.Visible()];
        _empty.Visible = visible.Length == 0;
        foreach (ReportEntry entry in visible)
        {
            _list.AddChild(Entry(entry, log.IsFresh(entry), atlas));
        }
    }

    /// <summary>Builds one entry.</summary>
    /// <remarks>
    /// <para>Purpose: A head with the tag, the kind, the Replay placeholder and the gold dot, then the body, over a divider.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The entry's control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <param name="fresh">Whether it gets a gold dot.</param>
    /// <param name="atlas">The flag atlas.</param>
    private static PanelContainer Entry(ReportEntry entry, bool fresh, FlagAtlas atlas)
    {
        var frame = new PanelContainer { Name = "Report" + entry.Number };
        frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthBottom = 1, ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 10f, ContentMarginBottom = 10f });
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 8);
        if (entry.Tag.Length > 0)
        {
            var tag = new Label { Text = entry.Tag };
            tag.AddThemeFontSizeOverride("font_size", 11);
            tag.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            var box = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 5f, ContentMarginRight = 5f, ContentMarginTop = 1f, ContentMarginBottom = 1f };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(3);
            tag.AddThemeStyleboxOverride("normal", box);
            head.AddChild(tag);
        }

        var kind = new Label { Text = entry.Label };
        kind.AddThemeFontSizeOverride("font_size", 13);
        kind.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        head.AddChild(kind);
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (entry.Model is { Length: > 0 } model)
        {
            var label = new Label { Text = model, Name = "ReportModel" };
            label.AddThemeFontSizeOverride("font_size", 11);
            label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            head.AddChild(label);
        }
        if (entry.Kind == ReportKind.Turn)
        {
            var replay = new Button { Text = "Replay", Disabled = true, FocusMode = FocusModeEnum.None, Name = "ReportReplay" };
            replay.AddThemeFontSizeOverride("font_size", 11);
            replay.SetTip(ControlTips.Unavailable("Replay"));
            head.AddChild(replay);
        }

        if (fresh)
        {
            var dot = new Panel { Name = "FreshDot", CustomMinimumSize = new Vector2(7f, 7f), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            var round = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Selection) };
            round.SetCornerRadiusAll(4);
            dot.AddThemeStyleboxOverride("panel", round);
            head.AddChild(dot);
        }

        column.AddChild(head);
        if (entry.Speech is { } speech)
        {
            column.AddChild(SpeechBody.Build(speech));
        }
        else
        {
            var body = new ReportBody();
            body.ShowReport(entry.Body, atlas);
            column.AddChild(body);
        }
        frame.AddChild(column);
        return frame;
    }
}
