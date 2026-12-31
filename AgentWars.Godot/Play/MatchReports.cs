using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Battles.Reports;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Godot.Play;

/// <summary>Files a report for each resolved turn and each side that goes out, and shows it.</summary>
/// <remarks>
/// <para>Purpose: Makes the entries of the Reports tab and the informational toast. It runs when a view is shown, which is after the turn's playback has ended, and it reports each turn once even when the host sends the same view again. An error toast is never filed here. A replay of a recording has no such object, so it files nothing.</para>
/// <para>When to use: Once for a played match.</para>
/// <para>Expected outcome: The log fills, the Reports tab and its count follow, and a toast shows what the turn did.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchReports
{
    /// <summary>The chrome that holds the console and the toast.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>Where each unit came from, as far as any view has shown it, so a lost unit still has its flag.</summary>
    private readonly UnitOriginLedger _origins = new();

    /// <summary>The log.</summary>
    private ReportLog _log = ReportLog.Empty;

    /// <summary>The last view that was reported.</summary>
    private MatchView? _before;

    /// <summary>The turn that was last reported, so a view that comes again adds nothing.</summary>
    private int _reportedTurn;

    /// <summary>The strategic units that battles destroyed, until a turn's report names them.</summary>
    private readonly PendingDestroyed _destroyed = new();

    /// <summary>The flags of the map.</summary>
    private FlagAtlas? _atlas;

    /// <summary>The map of the match.</summary>
    private GameMap? _map;

    /// <summary>Raised with a one-line plain copy of each summary that goes on the toast.</summary>
    /// <remarks>
    /// <para>Purpose: The AI activity log copies each turn update.</para>
    /// <para>When to use: Subscribed once, by the match.</para>
    /// <para>Expected outcome: Raised once for each toast, with no flags or icons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? Toasted;

    /// <summary>Joins the reports to the console.</summary>
    /// <remarks>
    /// <para>Purpose: The tab's opening, leaving and filter change the log.</para>
    /// <para>When to use: When the match's chrome is made.</para>
    /// <para>Expected outcome: A ready object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match's chrome.</param>
    public MatchReports(MatchChrome chrome)
    {
        _chrome = chrome;
        chrome.Console.ReportsOpened += () => Change(_log.Open());
        chrome.Console.ReportsLeft += () => Change(_log.Leave());
        chrome.Console.ReportFilterChosen += seat => Change(_log.Filtered(seat));
    }

    /// <summary>Notes the origins that the host's birth records give.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that the turn removed, and that this client never saw, still shows its flag in the summary.</para>
    /// <para>When to use: For each view that is shown, before <see cref="OnView"/>.</para>
    /// <para>Expected outcome: The origins are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="births">The records that came beside the view.</param>
    public void NoteBirths(ImmutableArray<UnitBirth> births) => _origins.Note(births);

    /// <summary>Files what the shown view tells.</summary>
    /// <remarks>
    /// <para>Purpose: A turn summary from the viewing seat's last turn, and a notice for each side that is newly out. Both go on one toast.</para>
    /// <para>When to use: When a view has been shown, after the playback of its turn.</para>
    /// <para>Expected outcome: New entries and a toast, or nothing when the turn changed nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view that is shown now.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    public void OnView(GameMap map, MatchView view, SeatId? viewer, TurnPlayback? playback = null, ImmutableArray<TurnReport> reports = default)
    {
        _map = map;
        _atlas ??= FlagAtlas.Load(map);
        MatchView? before = _before;
        _before = view;
        Remember(before);
        Remember(view);
        List<ReportSection> shown = [];
        TurnReport? report = view.Own.LastTurn;
        if ((report is not null || !reports.IsDefaultOrEmpty) && view.TurnNumber > _reportedTurn && before is not null)
        {
            _reportedTurn = view.TurnNumber;
            TurnSummaryContext context = Context(map, view, viewer) with { UnseenBattles = UnknownBattleSentence.Of(playback?.UnseenBattles ?? []), DestroyedInBattle = _destroyed.Take() };
            ReportText? summary = (report is not null ? TurnSummary.Build(report, context) : ObserverTurnSummary.Build(reports, context))?.WithOrigins(_origins.OriginOf);
            if (summary is not null)
            {
                _log = _log.File(ReportKind.Turn, ReportLog.Tag(view.TurnNumber - 1), summary);
                shown.AddRange(summary.Sections);
            }
        }

        foreach (string notice in KnockoutNotices.Between(map, before, view, seat => before is null ? 0 : seat == before.Seat ? before.Own.Units.Length : before.OtherUnits.Count(unit => unit.Owner == Owner.Of(seat))))
        {
            _log = _log.File(ReportKind.Notice, ReportLog.Tag(view.TurnNumber - 1), ReportText.Plain(notice));
            shown.Add(new ReportSection(string.Empty, null, [ReportLine.Of(notice)]));
        }

        Change(_log);
        if (shown.Count > 0)
        {
            _chrome.ReportToast.ShowReport(new ReportText([.. shown]), _atlas);
            Toasted?.Invoke(string.Join(" ", shown.SelectMany(section => (section.Title.Length > 0 ? new[] { section.Title } : []).Concat(section.Lines.Select(line => line.Text)))));
        }
    }

    /// <summary>Shows the summary of a replayed turn as a toast, and files nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's replay shows the turn update with <c>skipReport</c>, so the toast comes back for each step and the log gains no entry.</para>
    /// <para>When to use: When a step of the replay of the running match lands, after the first.</para>
    /// <para>Expected outcome: The toast shows the turn's summary, or is hidden when the turn changed nothing. The reported turn and the log stay as they are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The step's view.</param>
    /// <param name="reports">Every seat's report of the turn for a step of every side, and empty for a player's.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    public void ShowStep(GameMap map, MatchView view, ImmutableArray<TurnReport> reports, SeatId? viewer)
    {
        _atlas ??= FlagAtlas.Load(map);
        _chrome.ReportToast.Dismiss();
        if (StepSummary.Build(view, reports.IsDefault ? [] : reports, Context(map, view, viewer))?.WithOrigins(_origins.OriginOf) is { } summary)
        {
            _chrome.ReportToast.ShowReport(summary, _atlas);
        }
    }

    /// <summary>Shows a report as a toast and files nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A replayed beat shows its losses again, without a second entry in the log.</para>
    /// <para>When to use: When a step of a battle's replay lands, after the first.</para>
    /// <para>Expected outcome: The toast shows the text, or is hidden when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="text">The text, or null.</param>
    public void ShowOnly(GameMap map, ReportText? text)
    {
        _atlas ??= FlagAtlas.Load(map);
        _chrome.ReportToast.Dismiss();
        if (text is not null)
        {
            _chrome.ReportToast.ShowReport(text.WithOrigins(_origins.OriginOf), _atlas);
        }
    }

    /// <summary>Files what the commanders said.</summary>
    /// <remarks>
    /// <para>Purpose: Each commander's words of a turn make one entry, which later words of the same turn update. Words that arrive before the first view wait in the caller.</para>
    /// <para>When to use: When the message store has news, and after a restart of a feed.</para>
    /// <para>Expected outcome: The log holds one Message entry for each commander and turn, with the model that led the commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dispatches">What the commanders said.</param>
    /// <param name="context">The names, the viewer and the models.</param>
    public void NoteSpeech(IEnumerable<CommanderDispatch> dispatches, SpeechContext context)
    {
        ArgumentNullException.ThrowIfNull(dispatches);
        ArgumentNullException.ThrowIfNull(context);
        ReportLog log = _log;
        foreach (CommanderDispatch dispatch in dispatches.Where(dispatch => dispatch.HasProse))
        {
            log = log.FileSpeech(dispatch.Beat is { } beat ? ReportLog.BeatTag(beat) : ReportLog.Tag(dispatch.Turn), SpeechReport.Build(dispatch, context.NameOf, context.Codes, context.Viewer), dispatch.Turn, context.ModelOf(dispatch.Seat), dispatch.BattlePart);
        }

        if (!ReferenceEquals(log, _log) && _map is not null && _before is not null)
        {
            Change(log);
        }
        else
        {
            _log = log;
        }
    }

    /// <summary>Notes the strategic units that a battle destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: After a Fight battle the held report of that turn names them. After a battle from a marker the next turn's report does.</para>
    /// <para>When to use: When a battle's end notice arrives.</para>
    /// <para>Expected outcome: The next turn report that is built says so in each owner's section, once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units that the notice names.</param>
    public void AddDestroyed(IEnumerable<DestroyedBattleUnit> units) => _destroyed.Add(units);

    /// <summary>Files the report or the notice of a battle's beat, and shows it as a toast when asked.</summary>
    /// <remarks>
    /// <para>Purpose: A beat's losses and a battle's summary belong in the Reports tab under the beat's tag, as a turn's report does under the turn's.</para>
    /// <para>When to use: When a beat's playback starts, and when a battle that the player fought ends.</para>
    /// <para>Expected outcome: The entry is on top of the log. Nothing happens before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of entry.</param>
    /// <param name="tag">The beat's tag.</param>
    /// <param name="text">The text.</param>
    /// <param name="toast">Whether to show the text as a toast too.</param>
    public void FileBeat(ReportKind kind, string tag, ReportText text, bool toast)
    {
        if (_map is null || _atlas is null)
        {
            return;
        }

        // A beat report names its lost sub-units, which take their parents' flags.
        text = text.WithOrigins(_origins.OriginOf);
        Change(_log.File(kind, tag, text));
        if (toast)
        {
            _chrome.ReportToast.ShowReport(text, _atlas);
            Toasted?.Invoke(string.Join(" ", text.Sections.SelectMany(section => (section.Title.Length > 0 ? new[] { section.Title } : []).Concat(section.Lines.Select(line => line.Text)))));
        }
    }

    /// <summary>Readies the log for the match's map before any view is reported.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is loaded inside a battle holds its first turn report until the battle closes, and the beats before that must still be filed.</para>
    /// <para>When to use: Once, after the log is made.</para>
    /// <para>Expected outcome: Beat reports are filed from the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    public void Prepare(GameMap map)
    {
        _map = map;
        _atlas ??= FlagAtlas.Load(map);
    }

    /// <summary>Files a plain notice under the turn that is on screen, with no toast.</summary>
    /// <remarks>
    /// <para>Purpose: The notice that a player lost connection belongs in Reports, while its banner is the toast.</para>
    /// <para>When to use: When a banner that is filed in Reports first appears.</para>
    /// <para>Expected outcome: The entry is on top of the log. Nothing happens before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notice">The sentence.</param>
    public void FileNotice(string notice)
    {
        if (_map is null || _atlas is null || _before is null)
        {
            return;
        }

        Change(_log.File(ReportKind.Notice, ReportLog.Tag(_before.TurnNumber), ReportText.Plain(notice)));
    }

    /// <summary>Redraws the tab and the count.</summary>
    /// <remarks>
    /// <para>Purpose: Every change of the log shows in the console.</para>
    /// <para>When to use: After the log changes.</para>
    /// <para>Expected outcome: The tab and the rail follow the log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The new log.</param>
    private void Change(ReportLog log)
    {
        _log = log;
        ImmutableArray<(SeatId Id, string Name)> sides = _map is null || _before is null ? [] : [.. _before.Seats.Select(seat => (seat.Id, SideNames.Of(_map, seat)))];
        _chrome.Console.ShowReports(_log, sides, _atlas ?? throw new InvalidOperationException("No view has been shown."));
    }

    /// <summary>Notes where each unit in a view came from.</summary>
    /// <remarks>
    /// <para>Purpose: A lost unit is gone from the view that reports it, so its flag comes from the views before.</para>
    /// <para>When to use: For each view.</para>
    /// <para>Expected outcome: The origins are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view, or null.</param>
    private void Remember(MatchView? view)
    {
        _origins.Note(view);
    }

    /// <summary>Makes the context of a summary.</summary>
    /// <remarks>
    /// <para>Purpose: Names, codes and holders for the builders.</para>
    /// <para>When to use: By <see cref="OnView"/>.</para>
    /// <para>Expected outcome: The context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The viewing seat.</param>
    private static TurnSummaryContext Context(GameMap map, MatchView view, SeatId? viewer)
    {
        Dictionary<HexCell, Owner> holders = view.Controllers.ToDictionary(control => control.Cell, control => control.Owner);
        return new TurnSummaryContext(
            viewer,
            [.. view.Seats.Select(seat => seat.Id)],
            owner => SideNames.Of(map, view, owner),
            UnitLabels.Of,
            HexCodes.For(map),
            cell => holders.TryGetValue(cell, out Owner owner) ? owner : null);
    }
}
