using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Messages;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Keeps what the commanders say and shows it in the message window.</summary>
/// <remarks>
/// <para>Purpose: The host sends broadcasts, strategy notes and messages as updates. This puts them together for each commander and turn, opens the window for new words, and gives a silent commander's tab its reason.</para>
/// <para>When to use: Created with the match screen and fed with its updates and each frame.</para>
/// <para>Expected outcome: The window opens for words that arrive while no turn is played back, and for those that waited until playback ended. A restart of a feed adds no news, so history never opens the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchMessages : IDisposable
{
    /// <summary>The window.</summary>
    /// <remarks>
    /// <para>Purpose: Drawn at the top of the map.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: A hidden window at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MessageWindow _window = new() { Name = "Messages" };

    /// <summary>The match screen.</summary>
    /// <remarks>
    /// <para>Purpose: The window is added to it and placed in it.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: Set at creation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchChrome _chrome;

    /// <summary>The commanders' state.</summary>
    /// <remarks>
    /// <para>Purpose: A silent commander's reason comes from its card.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: Set at creation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchCommanders _commanders;

    /// <summary>The Reports log.</summary>
    /// <remarks>
    /// <para>Purpose: Each commander's words of a turn are filed there.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: Set at creation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchReports _reports;

    /// <summary>Reads the place of the newest battle view that arrived, or null.</summary>
    private readonly Func<BattlePlace?> _battle;

    /// <summary>Whether the messages that arrive now are the history that a restart began. The host sends it in parts and marks only the first. A part that is not full is the last one.</summary>
    private bool _history;

    /// <summary>The side that looks at the log.</summary>
    /// <remarks>
    /// <para>Purpose: Its own lines read `To You`.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: Null for an observer and until the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatId? _viewer;

    /// <summary>Dispatches that are not filed yet.</summary>
    /// <remarks>
    /// <para>Purpose: Words can arrive before the first view names the sides.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: Empty when everything is filed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<CommanderDispatch> _unfiled = [];

    /// <summary>The state of the window.</summary>
    /// <remarks>
    /// <para>Purpose: Replaced by every change.</para>
    /// <para>When to use: By every method.</para>
    /// <para>Expected outcome: Shut at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MessageWindowModel _model = MessageWindowModel.Shut;

    /// <summary>The names of the AI sides, in side order.</summary>
    /// <remarks>
    /// <para>Purpose: The tabs.</para>
    /// <para>When to use: By <see cref="OnView"/>.</para>
    /// <para>Expected outcome: Empty until the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<(SeatId Seat, string Label)> _opponents = [];

    /// <summary>The names of every side.</summary>
    /// <remarks>
    /// <para>Purpose: The recipients of lines.</para>
    /// <para>When to use: By <see cref="OnView"/>.</para>
    /// <para>Expected outcome: Empty until the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Dictionary<SeatId, string> _names = [];

    /// <summary>The table that turns side codes into names.</summary>
    /// <remarks>
    /// <para>Purpose: Text of commanders names sides by their codes.</para>
    /// <para>When to use: By <see cref="OnView"/>.</para>
    /// <para>Expected outcome: Empty until the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private IReadOnlyDictionary<string, string> _codes = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Words that wait for their turn on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The window does not open while a turn is played back.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: Empty when nothing waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<CommanderDispatch> _waiting = [];

    /// <summary>Whether the window must be drawn again.</summary>
    /// <remarks>
    /// <para>Purpose: Drawing is done only for a change.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: True at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _dirty = true;

    /// <summary>Everything the commanders said.</summary>
    /// <remarks>
    /// <para>Purpose: The Reports tab reads the same store.</para>
    /// <para>When to use: By <see cref="Take"/>.</para>
    /// <para>Expected outcome: Empty at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderSpeech Speech { get; private set; } = CommanderSpeech.Empty;

    /// <summary>Adds the window to the match screen.</summary>
    /// <remarks>
    /// <para>Purpose: It sits just above the map's toast.</para>
    /// <para>When to use: When the match screen is built.</para>
    /// <para>Expected outcome: A hidden window that raises the clicks of its tabs and close button to the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match screen.</param>
    /// <param name="commanders">The commanders' state.</param>
    /// <param name="reports">The Reports log.</param>
    /// <param name="battle">Reads the newest battle that arrived, for the tag of a battle message.</param>
    public MatchMessages(MatchChrome chrome, MatchCommanders commanders, MatchReports reports, Func<BattlePlace?> battle)
    {
        _battle = battle;
        _chrome = chrome;
        _reports = reports;
        _commanders = commanders;
        chrome.AddChild(_window);
        chrome.MoveChild(_window, chrome.ReportToast.GetIndex() + 1);
        _window.TabChosen += seat =>
        {
            _model = _model.Choose(seat);
            _dirty = true;
        };
        _window.Dismissed += Dismiss;
    }

    /// <summary>Closes the window and the map toast with it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference hides both when the player starts planning, and the window's own button does the same.</para>
    /// <para>When to use: By the window's close button and by the closer that watches the planning actions.</para>
    /// <para>Expected outcome: The window is shut and the toast hidden. The lines stay in the store.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dismiss()
    {
        _model = MessageWindowModel.Shut;
        _dirty = true;
        _chrome.ReportToast.Dismiss();
    }

    /// <summary>Opens the window on words that a replay step names, or shuts it.</summary>
    /// <remarks>
    /// <para>Purpose: A step of the replay of the running match shows what the commanders said then. The words come from the store, so nothing is read, filed or counted again.</para>
    /// <para>When to use: When a replay step lands, and with no words when the replay is left.</para>
    /// <para>Expected outcome: The window shows the dispatches, or is shut when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dispatches">The dispatches of the step.</param>
    public void ShowPast(IReadOnlyList<CommanderDispatch> dispatches)
    {
        _model = MessageWindowModel.Shut;
        if (!dispatches.Count.Equals(0) && !_opponents.IsEmpty)
        {
            _model = _model.Show(_opponents, dispatches, Standings());
        }

        _dirty = true;
    }

    /// <summary>Gives every dispatch of the store that has words.</summary>
    /// <remarks>
    /// <para>Purpose: A replay step picks its own from them.</para>
    /// <para>When to use: When a replay step lands.</para>
    /// <para>Expected outcome: The dispatches in the order of turn, side and part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<CommanderDispatch> Dispatches() => Speech.All();

    /// <summary>Watches the planning actions that close the window, when the match gives it one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the watching out of the model's own code.</para>
    /// <para>When to use: Set once by the match.</para>
    /// <para>Expected outcome: Asked each frame by <see cref="Process"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Action? Closer { get; set; }

    /// <summary>Learns the sides.</summary>
    /// <remarks>
    /// <para>Purpose: The tabs are the AI sides, and side codes in texts are named by the sides of the match.</para>
    /// <para>When to use: Each time a view is shown.</para>
    /// <para>Expected outcome: The names are those of the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The side that looks, or null for an observer.</param>
    public void OnView(GameMap map, MatchView view, SeatId? viewer)
    {
        _viewer = viewer;
        _opponents = [.. view.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => (seat.Id, SideNames.Of(map, seat)))];
        _names = view.Seats.ToDictionary(seat => seat.Id, seat => SideNames.Of(map, seat));
        _codes = SideCodeText.Names([.. view.Seats.Select(seat => (seat.Code, SideNames.Of(map, seat)))]);
        _dirty = true;
    }

    /// <summary>Takes in an update of the host.</summary>
    /// <remarks>
    /// <para>Purpose: A words update or a messages update changes the store, and what it changed waits to be shown. Other updates are not its business.</para>
    /// <para>When to use: For each update the match screen reads.</para>
    /// <para>Expected outcome: The store is replaced and the news is queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update, which may be null.</param>
    public void Take(ClientUpdate? update)
    {
        SpeechTaken taken;
        switch (update)
        {
            case CommanderWordsArrived words:
                taken = Speech.TakeWords(words.IsRestart, words.Lines.Select(line => new SpokenWords(line.From, line.TurnNumber, line.Broadcast, line.Strategy) { Battle = line.Battle, Beat = line.Beat }));
                break;
            case MessagesArrived messages:
                _history |= messages.IsRestart;
                BattlePlace? newest = _battle();
                taken = Speech.TakeMessages(messages.IsRestart, messages.Messages.Where(line => line.To is not null).Select(line => new SpokenMessage(line.From, line.To!.Value, line.TurnNumber, line.Text) { InBattle = line.InBattle }.PlacedIn(newest, _history)));
                _history &= messages.Messages.Length == MessagesUpdate.PartSize;
                break;
            default:
                return;
        }

        Speech = taken.Speech;
        _waiting.AddRange(taken.Changed);
        _unfiled.AddRange(taken.Changed.IsEmpty && IsRestart(update) ? Speech.All() : taken.Changed);
    }

    /// <summary>Notes that a view arrived, which ends a history that came in parts.</summary>
    /// <remarks>
    /// <para>Purpose: A history whose last part is full has no shorter part to end it, and the host sends it without a view in between, so the messages after a view are live.</para>
    /// <para>When to use: For each match view or battle update that the match screen reads.</para>
    /// <para>Expected outcome: The next messages are no history, unless they restart the feed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void EndHistory() => _history = false;

    /// <summary>Shows what waited, counts the seconds and draws the window.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing opens while a turn is played back.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The model is updated, and the window drawn and placed when it is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The seconds since the last frame.</param>
    /// <param name="busy">Whether a turn is being played back or waits to be.</param>
    public void Process(double seconds, bool busy)
    {
        Closer?.Invoke();
        if (_unfiled.Count > 0 && _names.Count > 0)
        {
            // Reports file what the commanders said, as the reference does. A human's own lines, and lines between humans, come with the chat.
            _reports.NoteSpeech(_unfiled.Where(dispatch => _opponents.Any(opponent => opponent.Seat == dispatch.Seat)), new SpeechContext(seat => _names.TryGetValue(seat, out string? name) ? name : "Side " + seat.Number, _codes, _viewer, _commanders.ModelLabel));
            _unfiled.Clear();
        }

        if (!busy && _waiting.Count > 0 && !_opponents.IsEmpty)
        {
            _model = _model.Show(_opponents, _waiting, Standings());
            _waiting.Clear();
            _dirty = true;
        }

        if (_model.Open)
        {
            MessageWindowModel ticked = _model.Tick(seconds);
            _dirty |= ticked.Open != _model.Open;
            _model = ticked;
        }

        if (_dirty)
        {
            _dirty = false;
            _window.Show(_model, _names, _codes);
        }

        if (_model.Open)
        {
            _window.Place(_chrome.ConsoleLeft(), _chrome.Size, TopBar.BarHeight + 12f, _chrome.Minimap.ObstacleRight);
        }
    }

    /// <summary>Tells whether an update restarts its feed.</summary>
    /// <remarks>
    /// <para>Purpose: After a restart the store holds the whole history, and the Reports log files what it lacks.</para>
    /// <para>When to use: By <see cref="Take"/>.</para>
    /// <para>Expected outcome: True for a words or messages update that restarts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    /// <returns>Whether it restarts.</returns>
    private static bool IsRestart(ClientUpdate? update) => update is CommanderWordsArrived { IsRestart: true } or MessagesArrived { IsRestart: true };

    /// <summary>Says what the host reports about each commander.</summary>
    /// <remarks>
    /// <para>Purpose: A silent commander's tab gets its reason from this.</para>
    /// <para>When to use: By <see cref="Process"/>.</para>
    /// <para>Expected outcome: A table from side to what the host says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The table.</returns>
    private Dictionary<SeatId, SeatStanding> Standings() => _commanders.Cards.ToDictionary(card => card.Seat, card => new SeatStanding(card.Phase, card.OutTurn, card.TimedOutTurn) { NotInBattle = _battle()?.Excludes(card.Seat) == true, NoModel = card.NoModel, NoUnitsInBattle = card.NoUnitsInBattle });

    /// <summary>Frees the window.</summary>
    /// <remarks>
    /// <para>Purpose: The window is a node that this class made, so it frees it when the match screen goes.</para>
    /// <para>When to use: When the match screen is freed.</para>
    /// <para>Expected outcome: The window is queued for freeing when it still exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        if (GodotObject.IsInstanceValid(_window))
        {
            _window.QueueFree();
        }
    }
}
