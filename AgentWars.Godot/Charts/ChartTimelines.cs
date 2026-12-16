using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The relationship stacks and the stance, agreement and posture strips of the charts dialog.</summary>
/// <remarks>
/// <para>Purpose: Builds the blocks above the legend, keeps their dropdowns, and fills them from each snapshot while keeping the chosen subject and side. Every rule and word comes from Presentation. The dialog owns the blocks' layout and resizing.</para>
/// <para>When to use: One for each build of the dialog's body. The dialog drops it when it clears the body.</para>
/// <para>Expected outcome: The timelines follow the dialog's snapshot and their dropdowns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ChartTimelines
{
    /// <summary>The dialog that wraps each block, names the sides and holds the snapshot shown.</summary>
    private readonly ChartsDialog _dialog;

    /// <summary>The dialog's shared tooltip, given to every stack and strip.</summary>
    private readonly ChartTooltip _tooltip;

    /// <summary>The Relationships block's content, refilled with one stack for each subject.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the relationship stacks, or the notice that no commander reports on any side. A property, as in the other plain classes that hold nodes, because the dialog's body owns and frees the node.</para>
    /// <para>When to use: Refilled by <see cref="Fill"/>.</para>
    /// <para>Expected outcome: Null before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private VBoxContainer? Stacks { get; set; }

    /// <summary>The stance strip of the side chosen in the subject dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how each commander sees the chosen subject, turn by turn. A property, as in the other plain classes that hold nodes, because the dialog's body owns and frees the node.</para>
    /// <para>When to use: Set by <see cref="RefreshStance"/>.</para>
    /// <para>Expected outcome: Null before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private StanceStripView? Stance { get; set; }

    /// <summary>The agreement strip, filtered by the kind and with dropdowns.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the agreements each commander keeps, turn by turn. A property, as in the other plain classes that hold nodes, because the dialog's body owns and frees the node.</para>
    /// <para>When to use: Set by <see cref="RefreshAgreements"/>.</para>
    /// <para>Expected outcome: Null before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private AgreementStripView? Agreements { get; set; }

    /// <summary>The posture strip of every AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which posture each commander held, turn by turn. A property, as in the other plain classes that hold nodes, because the dialog's body owns and frees the node.</para>
    /// <para>When to use: Given each snapshot by <see cref="Fill"/>.</para>
    /// <para>Expected outcome: Null before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PostureStripView? Postures { get; set; }

    /// <summary>The dropdown of the side whose stances the stance strip shows.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the stance strip's subject, one entry for each side some commander reports on. A property, as in the other plain classes that hold nodes, because the dialog's body owns and frees the node.</para>
    /// <para>When to use: Refilled by <see cref="Fill"/>, read by <see cref="RefreshStance"/>.</para>
    /// <para>Expected outcome: Null before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OptionButton? SubjectSelect { get; set; }

    /// <summary>The dropdown of the agreement kind.</summary>
    /// <remarks>
    /// <para>Purpose: Filters the agreement strip, with All first and then each kind in order. A property, as in the other plain classes that hold nodes, because the dialog's body owns and frees the node.</para>
    /// <para>When to use: Read by <see cref="RefreshAgreements"/>.</para>
    /// <para>Expected outcome: Null before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OptionButton? KindSelect { get; set; }

    /// <summary>The dropdown of the other side in an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Filters the agreement strip, with All sides first and then each seat in number order. A property, as in the other plain classes that hold nodes, because the dialog's body owns and frees the node.</para>
    /// <para>When to use: Refilled by <see cref="Fill"/>, read by <see cref="RefreshAgreements"/>.</para>
    /// <para>Expected outcome: Null before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OptionButton? WithSelect { get; set; }

    /// <summary>The sides some commander reports on, in the order of the subject dropdown's entries.</summary>
    private ImmutableArray<SeatId> _subjects = [];

    /// <summary>Every seat in number order, matching the with dropdown's entries after All sides.</summary>
    private ImmutableArray<SeatId> _withSeats = [];

    /// <summary>Builds timelines for one dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the dialog and its tooltip for the blocks that <see cref="Build"/> lays out.</para>
    /// <para>When to use: When the dialog builds its body.</para>
    /// <para>Expected outcome: Timelines with no blocks yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dialog">The dialog that holds the timelines.</param>
    /// <param name="tooltip">The dialog's shared tooltip.</param>
    public ChartTimelines(ChartsDialog dialog, ChartTooltip tooltip)
    {
        _dialog = dialog;
        _tooltip = tooltip;
    }

    /// <summary>Adds the timeline blocks and their keys to the body.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out, in order, the Relationships block, the Stance block with its subject dropdown, the Agreements block with its kind and with dropdowns and its key, and the Posture block with its color key.</para>
    /// <para>When to use: Once, first in a freshly cleared body, before the legend.</para>
    /// <para>Expected outcome: Empty blocks whose dropdowns refresh their strips when changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The dialog's body.</param>
    public void Build(VBoxContainer body)
    {
        Stacks = new VBoxContainer { Name = "Stacks" };
        Stacks.AddThemeConstantOverride("separation", 16);
        body.AddChild(_dialog.Block(ChartsText.RelationshipsBlock, Stacks));
        SubjectSelect = Dropdown("Subject", ChartsText.SubjectTip, _ => RefreshStance());
        Stance = new StanceStripView { Name = "StanceStrip", NameOf = _dialog.NameOf, Tooltip = _tooltip, Host = _dialog, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        body.AddChild(_dialog.Block(ChartsText.StanceBlock, Stance, Caption(ChartsText.HowTheySee), SubjectSelect));
        KindSelect = Dropdown("Kind", ChartsText.KindTip, _ => RefreshAgreements());
        KindSelect.AddItem("All");
        foreach (AgentWars.Core.Diplomacy.AgreementKind kind in AgentWars.Core.Diplomacy.AgreementNames.Kinds)
        {
            KindSelect.AddItem(AgentWars.Core.Diplomacy.AgreementNames.Label(kind));
        }

        WithSelect = Dropdown("With", ChartsText.WithTip, _ => RefreshAgreements());
        Agreements = new AgreementStripView { Name = "AgreementStrip", NameOf = _dialog.NameOf, Tooltip = _tooltip, Host = _dialog, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, DisplayText = DisplayText };
        PanelContainer agreementBlock = _dialog.Block(ChartsText.AgreementsBlock, Agreements, Caption("Kind"), KindSelect, Caption("With"), WithSelect);
        body.AddChild(agreementBlock);
        body.AddChild(KeyLine(ChartsText.AgreementLegend));
        Postures = new PostureStripView { Name = "PostureStrip", NameOf = _dialog.NameOf, Tooltip = _tooltip, Host = _dialog, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        body.AddChild(_dialog.Block(ChartsText.PostureBlock, Postures));
        body.AddChild(PostureKey());
    }

    /// <summary>Fills the stacks, the dropdowns and the strips from a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds one relationship stack for each subject, refills the subject and with dropdowns while keeping the side chosen in each when it is still listed, then refreshes the three strips.</para>
    /// <para>When to use: Each time the dialog applies a non-empty snapshot, after <see cref="Build"/>.</para>
    /// <para>Expected outcome: The timelines show the snapshot. Does nothing before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot the dialog applies.</param>
    public void Fill(ChartsSnapshot snapshot)
    {
        if (Stacks is null || SubjectSelect is null || WithSelect is null)
        {
            return;
        }

        foreach (Node child in Stacks.GetChildren())
        {
            Stacks.RemoveChild(child);
            child.QueueFree();
        }

        _subjects = RelationshipRules.Subjects(snapshot);
        if (_subjects.IsEmpty)
        {
            Stacks.AddChild(KeyLine(ChartsText.NoReporterOnAnySide));
        }

        var grid = new HFlowContainer();
        grid.AddThemeConstantOverride("h_separation", 28);
        grid.AddThemeConstantOverride("v_separation", 16);
        foreach (SeatId subject in _subjects)
        {
            var stack = new RelationshipStackView { Tooltip = _tooltip, Host = _dialog };
            stack.Fill(snapshot, snapshot.Seats.First(seat => seat.Seat == subject), _dialog.Viewer == subject);
            grid.AddChild(stack);
        }

        Stacks.AddChild(grid);
        int subjectAt = Math.Max(0, SubjectSelect.Selected);
        string? subjectKept = subjectAt < SubjectSelect.ItemCount && SubjectSelect.Selected >= 0 ? SubjectSelect.GetItemText(subjectAt) : null;
        SubjectSelect.Clear();
        foreach (SeatId subject in _subjects)
        {
            SubjectSelect.AddItem(_dialog.NameOf(subject));
        }

        if (SubjectSelect.ItemCount > 0)
        {
            SubjectSelect.Selected = Math.Max(0, Enumerable.Range(0, _subjects.Length).FirstOrDefault(index => _dialog.NameOf(_subjects[index]) == subjectKept));
        }

        int withAt = WithSelect.Selected;
        SeatId? withKept = withAt > 0 && withAt - 1 < _withSeats.Length ? _withSeats[withAt - 1] : null;
        _withSeats = [.. snapshot.Seats.OrderBy(seat => seat.Seat.Number).Select(seat => seat.Seat)];
        WithSelect.Clear();
        WithSelect.AddItem("All sides");
        foreach (SeatId seat in _withSeats)
        {
            WithSelect.AddItem(_dialog.NameOf(seat));
        }

        WithSelect.Selected = withKept is { } kept && _withSeats.IndexOf(kept) >= 0 ? _withSeats.IndexOf(kept) + 1 : 0;
        RefreshStance();
        RefreshAgreements();
        Postures?.SetSnapshot(snapshot);
    }

    /// <summary>Builds one of the timelines' dropdowns.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the subject, kind and with dropdowns the same width, clipping and tip, without taking the keyboard focus.</para>
    /// <para>When to use: While <see cref="Build"/> lays out a title row.</para>
    /// <para>Expected outcome: An empty dropdown named after its caption that calls back with the chosen index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="caption">The dropdown's name.</param>
    /// <param name="tip">The hover tip.</param>
    /// <param name="chosen">Called with the index of the chosen entry.</param>
    /// <returns>The dropdown.</returns>
    private static OptionButton Dropdown(string caption, string tip, Action<int> chosen)
    {
        var pick = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, FocusMode = Control.FocusModeEnum.None, FitToLongestItem = false, ClipText = true, Name = caption, CustomMinimumSize = new Vector2(150f, 26f) };
        pick.SetTip(tip);
        pick.ItemSelected += index => chosen((int)index);
        return pick;
    }

    /// <summary>Builds a small caption for a title row.</summary>
    /// <remarks>
    /// <para>Purpose: Labels a dropdown in a block's title row.</para>
    /// <para>When to use: Before a dropdown in the Stance and Agreements title rows.</para>
    /// <para>Expected outcome: A 13-point label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The caption.</param>
    /// <returns>The label.</returns>
    private static Label Caption(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 13);
        return label;
    }

    /// <summary>Builds a muted line of key or notice text.</summary>
    /// <remarks>
    /// <para>Purpose: The agreement key, the posture names, and the notice that no commander reports on any side.</para>
    /// <para>When to use: Under a strip, inside the posture key, or in the stacks.</para>
    /// <para>Expected outcome: A 12-point muted label that wraps at words unless told not to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="wrap">Whether the label wraps.</param>
    /// <returns>The label.</returns>
    private static Label KeyLine(string text, bool wrap = true)
    {
        var label = new Label { Text = text, AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Builds the color key of the posture strip.</summary>
    /// <remarks>
    /// <para>Purpose: Names every posture beside a swatch of its color, then explains the cell styles.</para>
    /// <para>When to use: Once, under the Posture block.</para>
    /// <para>Expected outcome: A flowing row of swatches and names in the order of the posture enum, ending with the posture legend.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The key.</returns>
    private static HFlowContainer PostureKey()
    {
        var key = new HFlowContainer();
        key.AddThemeConstantOverride("h_separation", 6);
        foreach (AgentWars.Core.Campaigns.Posture posture in Enum.GetValues<AgentWars.Core.Campaigns.Posture>())
        {
            key.AddChild(new ColorRect { Color = ChromeTheme.ToColor(ChartColors.PostureColor(posture)), CustomMinimumSize = new Vector2(10f, 10f), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
            key.AddChild(KeyLine(AgentWars.Core.Campaigns.Postures.Name(posture), false));
        }

        key.AddChild(KeyLine(ChartsText.PostureLegend, false));
        return key;
    }

    /// <summary>Replaces the side codes in an agreement's text with the sides' names.</summary>
    /// <remarks>
    /// <para>Purpose: Agreement terms and reasons name sides by code. The strip and its tooltip show names.</para>
    /// <para>When to use: Given to the agreement strip and to the agreement rules.</para>
    /// <para>Expected outcome: The text with each code of the dialog's snapshot replaced by that side's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text with side codes.</param>
    /// <returns>The text with names.</returns>
    private string DisplayText(string text) =>
        SideCodeText.Replace(text, SideCodeText.Names([.. _dialog.Snapshot.Seats.Select(seat => (seat.Code.Kind, seat.Name))]));

    /// <summary>Shows the stance strip of the chosen subject.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the strip from the dialog's snapshot for the side chosen in the subject dropdown.</para>
    /// <para>When to use: After a fill and when the subject dropdown changes.</para>
    /// <para>Expected outcome: The strip of the chosen subject, or an empty strip when no side has a reporter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void RefreshStance()
    {
        if (Stance is null || SubjectSelect is null || _subjects.IsEmpty || SubjectSelect.Selected < 0)
        {
            Stance?.SetStrip(new StanceStrip([], []));
            return;
        }

        Stance.SetStrip(RelationshipRules.Strip(_dialog.Snapshot, _subjects[SubjectSelect.Selected]));
    }

    /// <summary>Shows the agreement strip for the chosen kind and side.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the kind and with dropdowns, where the first entry of each means all, and rebuilds the strip from the dialog's snapshot.</para>
    /// <para>When to use: After a fill and when either dropdown changes.</para>
    /// <para>Expected outcome: The strip for the filter. Does nothing before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void RefreshAgreements()
    {
        if (Agreements is null || KindSelect is null || WithSelect is null)
        {
            return;
        }

        AgentWars.Core.Diplomacy.AgreementKind? kind = KindSelect.Selected > 0 ? AgentWars.Core.Diplomacy.AgreementNames.Kinds[KindSelect.Selected - 1] : null;
        SeatId? with = WithSelect.Selected > 0 && WithSelect.Selected - 1 < _withSeats.Length ? _withSeats[WithSelect.Selected - 1] : null;
        Agreements.SetStrip(AgreementStripRules.Build(_dialog.Snapshot, new AgreementStripFilter(kind, with), DisplayText));
    }
}
