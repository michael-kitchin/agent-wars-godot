using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Host.Clients;
using AgentWars.Host.Commanders;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Panels;

namespace AgentWars.Godot.Play;

/// <summary>Keeps the Commanders tab and the footer's status line in step with the host's commanders.</summary>
/// <remarks>
/// <para>Purpose: Feeds a <see cref="CommandersModel"/> from the views' seats and the host's reports, turns the Start and Stop button into a request, and shows the model in the console. The tab holds no rules.</para>
/// <para>When to use: One for each running match, made when the match's interface is built.</para>
/// <para>Expected outcome: The cards follow the host's reports, a planning card's clock moves four times a second, and pressing Start folds the console.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchCommanders
{
    /// <summary>How long the clock waits between redraws, in seconds.</summary>
    private const double ClockStep = 0.25;

    /// <summary>The match's session.</summary>
    private readonly IMatchSession _session;

    /// <summary>The console that shows the commanders.</summary>
    private readonly ConsoleFrame _console;

    /// <summary>Whether the first view of a saved match is still to open the console.</summary>
    private bool _resumed;

    /// <summary>The match's interface.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>The seats that were planning when the Ready button was last told.</summary>
    private ImmutableDictionary<SeatId, DateTimeOffset> _planning = ImmutableDictionary<SeatId, DateTimeOffset>.Empty;

    /// <summary>What the commanders are doing.</summary>
    private CommandersModel _model = CommandersModel.Empty;

    /// <summary>The tool groups, as the player set them.</summary>
    private ToolGroupsModel _tools = ToolGroupsModel.Start;

    /// <summary>The activity log of this match.</summary>
    private ActivityLog _activity = ActivityLog.Empty;

    /// <summary>The name shown for each AI seat, from the latest view.</summary>
    private ImmutableArray<(SeatId Id, string Name)> _sides = [];

    /// <summary>The turn of the latest view, or 0 before the first.</summary>
    private int _turn;

    /// <summary>Whether the tool groups or the log must be drawn again.</summary>
    private bool _toolsChanged = true;

    /// <summary>Seconds since the clock was last drawn.</summary>
    private double _sinceDrawn = ClockStep;

    /// <summary>Whether the model changed since it was last drawn.</summary>
    private bool _changed = true;

    /// <summary>Changes a commander during the match, or null when there is no desk.</summary>
    private readonly MatchCommanderSettings? _settings;

    /// <summary>Wires the console's button to the session.</summary>
    /// <remarks>
    /// <para>Purpose: Start and Stop reach the host through the session.</para>
    /// <para>When to use: When the match's interface is built.</para>
    /// <para>Expected outcome: Pressing Start turns planning on and folds the console. Pressing Stop turns it off and leaves the console as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The match's session.</param>
    /// <param name="chrome">The match's interface, whose console shows the commanders and whose Ready button reads their planning time.</param>
    /// <param name="settings">The settings of the commanders during the match, or null.</param>
    /// <param name="resumed">Whether a saved match is played on, which opens the console on Command with the first view.</param>
    public MatchCommanders(IMatchSession session, MatchChrome chrome, MatchCommanderSettings? settings = null, bool resumed = false)
    {
        _resumed = resumed;
        _session = session;
        _chrome = chrome;
        chrome.PlanningSince = PlanningSince;
        ConsoleFrame console = chrome.Console;
        _console = console;
        _settings = settings;
        console.SetCommanderControls(session.Commanders is not null);
        if (session.Commanders is not null)
        {
            console.PlanningTogglePressed += OnToggle;
            console.ToolToggled += OnToolToggled;
        }

        if (settings is not null)
        {
            console.CommanderButtonPressed += settings.Toggle;
            settings.SummaryChanged += (seat, text) =>
            {
                _model = _model.WithSummary(seat, text);
                _changed = true;
            };
        }
    }

    /// <summary>The commanders' cards.</summary>
    /// <remarks>
    /// <para>Purpose: The message window gives a silent commander its reason from its card.</para>
    /// <para>When to use: By the message window's model.</para>
    /// <para>Expected outcome: One card for each AI side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CommanderCard> Cards => _model.Cards;

    /// <summary>Names a commander's model.</summary>
    /// <remarks>
    /// <para>Purpose: A Message entry in Reports shows it at the right.</para>
    /// <para>When to use: When a commander's words are filed.</para>
    /// <para>Expected outcome: The model's name without its price, or null for a built-in commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    /// <returns>The name, or null.</returns>
    public string? ModelLabel(SeatId seat)
    {
        string name = CommanderTexts.ModelDisplayName(_model.Cards.FirstOrDefault(card => card.Seat == seat)?.Model);
        return name.Length > 0 ? name : null;
    }

    /// <summary>When a seat's commander started to plan.</summary>
    /// <remarks>
    /// <para>Purpose: The clock of the Ready button. A stand-in's seat has one, though it has no card.</para>
    /// <para>When to use: By the match's interface.</para>
    /// <para>Expected outcome: The moment, or null when the seat is not planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <returns>The moment, or null.</returns>
    private DateTimeOffset? PlanningSince(SeatId seat) => _model.PlanningStarts.TryGetValue(seat, out DateTimeOffset since) ? since : null;

    /// <summary>Takes the AI seats of a view.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the names and order of the cards, and marks a seat that was knocked out.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: One card for each AI seat, named as the rest of the interface names the side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="observing">Whether no human plays.</param>
    public void OnView(GameMap map, MatchView view, bool observing)
    {
        if (_resumed)
        {
            _resumed = false;
            if (ConsoleLaunch.TabFor(true, view.Result is not null, map.Hexes.Count > 0) is { } tab)
            {
                _console.Open(tab);
            }
        }

        _turn = view.TurnNumber;
        _sides = [.. view.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => (seat.Id, SideNames.Of(map, seat)))];
        _toolsChanged = true;
        _model = _model.Seated(view.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => (seat.Id, SideNames.Of(map, seat), seat.Knockout is null)), observing, view.TurnNumber);
        _changed = true;
        foreach (SeatSummary seat in view.Seats.Where(seat => seat.Kind == SeatKind.Ai))
        {
            _settings?.Name(seat.Id, SideNames.Of(map, seat), SideNames.Of(map, seat with { Nickname = null }));
        }
    }

    /// <summary>Reads the host's reports and draws.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cards, the sentence and the footer current without a node for each change.</para>
    /// <para>When to use: Each frame, from the main thread.</para>
    /// <para>Expected outcome: Every waiting report is applied. The console is drawn after a change and four times a second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Process(double delta)
    {
        TakeWaitingNews();
        TellPlanning();
        if (_toolsChanged)
        {
            _toolsChanged = false;
            _console.ShowTools(_tools);
            _console.ShowActivity(_activity, _sides);
        }

        if (_session.Commanders is { } controls)
        {
            CommandersModel planning = _model.WithPlanning(controls.PlanningOn).WithModelWanted(controls.AnySideHasModel);
            _changed |= !ReferenceEquals(planning, _model);
            _model = planning;
        }

        _sinceDrawn += delta;
        if (_changed || _sinceDrawn >= ClockStep)
        {
            _changed = false;
            _sinceDrawn = 0d;
            _console.ShowCommanders(_model, DateTimeOffset.UtcNow);
        }
    }

    /// <summary>Gives what the client knows about each AI seat's commander.</summary>
    /// <remarks>
    /// <para>Purpose: The end-of-match standings print each seat's model, consultations, thinking time and cost. The final view can arrive in the frame before the last Ready is read, so the waiting news is taken first.</para>
    /// <para>When to use: When a finished match's result is built.</para>
    /// <para>Expected outcome: One entry for each card. A seat with no model is marked built-in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StandingCommander> Standings()
    {
        TakeWaitingNews();
        return StandingCommander.FromCards(_model.Cards, id => _settings?.ModelLabelOf(id), seat => _settings?.EffortOf(seat));
    }

    /// <summary>Applies every waiting report.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the frame's processing and the standings.</para>
    /// <para>When to use: On the main thread.</para>
    /// <para>Expected outcome: The news queue is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void TakeWaitingNews()
    {
        while (_session.Commanders is { } controls && controls.TryReadNews(out CommanderNewsItem? item))
        {
            if (item is not null)
            {
                Take(item);
            }
        }
    }

    /// <summary>Takes one item of the host's news.</summary>
    /// <remarks>
    /// <para>Purpose: A status updates the cards and the tool counts, and a line or a stop goes to the activity log.</para>
    /// <para>When to use: For each item that the host posted.</para>
    /// <para>Expected outcome: The model, the counts or the log changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    private void Take(CommanderNewsItem item)
    {
        switch (item)
        {
            case { Kind: CommanderNewsKind.Status, Status: { } status }:
                _model = _model.Report(Reported(status));
                _tools = _tools.Counted(status.Seat, status.ToolCounts);
                _changed = true;
                _toolsChanged = true;
                break;
            case { Kind: CommanderNewsKind.Line or CommanderNewsKind.Stopped, Text: { } text }:
                string? name = item.Seat is { } seat ? _sides.FirstOrDefault(side => side.Id == seat).Name : null;
                _activity = _activity.Add(new ActivityLine(item.At, item.Seat, _turn, name, text, item.IsError));
                _toolsChanged = true;
                break;
            default:
                break;
        }
    }

    /// <summary>Copies a turn summary into the log as one plain line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes a one-line copy of each turn update toast into the log.</para>
    /// <para>When to use: When the map's toast shows a summary.</para>
    /// <para>Expected outcome: A line with no seat, and no flags or icons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The summary, as plain text.</param>
    public void NoteToast(string text)
    {
        _activity = _activity.Add(new ActivityLine(DateTimeOffset.UtcNow, null, _turn, null, text, false));
        _toolsChanged = true;
    }

    /// <summary>Switches a group, or Events, and tells the host.</summary>
    /// <remarks>
    /// <para>Purpose: The cells apply to every commander from its next consultation.</para>
    /// <para>When to use: When a cell is pressed.</para>
    /// <para>Expected outcome: The cell changes at once and the host gets the groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The group's id, or the Events cell's.</param>
    private void OnToolToggled(string id)
    {
        _tools = _tools.Toggle(id);
        _toolsChanged = true;
        _session.Commanders?.ChangeTools(_tools.Groups, _tools.EventsOn);
    }

    /// <summary>Handles a press of Start or Stop.</summary>
    /// <remarks>
    /// <para>Purpose: Starting folds the console and keeps its tab, as the reference does. Stopping does not fold it.</para>
    /// <para>When to use: When the console raises the press.</para>
    /// <para>Expected outcome: The host is asked to switch planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnToggle()
    {
        bool starting = _session.Commanders?.PlanningOn == false;
        _session.Commanders?.TogglePlanning();
        if (starting && _model.CanStart)
        {
            _console.FoldKeepingTab();
        }
    }

    /// <summary>Takes the host's status of every commander, as a joined player's cards follow it.</summary>
    /// <remarks>
    /// <para>Purpose: A match with no commander controls on this computer gets its cards, their state, model and cost from the host's status messages, read-only.</para>
    /// <para>When to use: When a <see cref="CommanderStatusArrived"/> update is read.</para>
    /// <para>Expected outcome: The cards follow the rows. A model's name stands on the card where the commander button would be.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The update.</param>
    public void Take(CommanderStatusArrived status)
    {
        foreach (CommanderReport report in CommanderStatusAdapter.Reports(status.Rows, DateTimeOffset.UtcNow))
        {
            _model = _model.Report(report);
            if (report.Model is not null)
            {
                _model = _model.WithSummary(report.Seat, CommanderTexts.ModelDisplayName(report.Model));
            }
        }

        _changed = true;
        TellPlanning();
    }

    /// <summary>Tells the Ready button when the set of planning seats changes.</summary>
    /// <remarks>
    /// <para>Purpose: A joined player's status messages move a start by a little each time, which the once-a-second tick covers, so only the set of seats counts.</para>
    /// <para>When to use: After news is applied.</para>
    /// <para>Expected outcome: The button is drawn again only when a seat started or stopped planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void TellPlanning()
    {
        ImmutableDictionary<SeatId, DateTimeOffset> now = _model.PlanningStarts;
        bool same = now.Count == _planning.Count && now.Keys.All(_planning.ContainsKey);
        _planning = now;
        if (!same)
        {
            _chrome.PlanningChanged();
        }
    }

    /// <summary>Copies a host status into the client's own report type.</summary>
    /// <remarks>
    /// <para>Purpose: The presentation project never references the host.</para>
    /// <para>When to use: For each status that arrives.</para>
    /// <para>Expected outcome: The same facts, with the host's state as a phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The host's status.</param>
    /// <returns>The report.</returns>
    private static CommanderReport Reported(CommanderStatus status) => new(
        status.Seat,
        CommanderStatusAdapter.PhaseOf(status.State))
    {
        Model = status.Model,
        PlanningSince = status.PlanningSince,
        TimedOutTurn = status.TimedOutTurn,
        Waited = status.Waited,
        CostUsd = status.CostUsd,
        Consultations = status.Consultations,
        ThinkTime = status.ThinkTime,
    };
}
