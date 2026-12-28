using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Chat;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Keeps the chat panel of a played match.</summary>
/// <remarks>
/// <para>Purpose: Joins the host's lines and views to the panel's model, shows the panel when the rules allow it, and sends what the player stages, edits and cancels.</para>
/// <para>When to use: Created with the match screen and fed with its updates, its views and each frame.</para>
/// <para>Expected outcome: A panel that writes to the host through the session. A line that the host sends shows after the turn resolves, and a restart of the feed adds no unread counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchChat : IDisposable
{
    /// <summary>The panel.</summary>
    private readonly ChatPanel _panel = new();

    /// <summary>The match screen.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>The session that sends the requests.</summary>
    private readonly IMatchSession _session;

    /// <summary>Tells whether the result screen or an end dialog shows.</summary>
    private readonly Func<bool> _endScreenShowing;

    /// <summary>What the panel decides.</summary>
    private ChatPanelState _state = ChatPanelState.Start;

    /// <summary>The viewer's drafts, from the last view.</summary>
    private ImmutableArray<MessageDraft> _drafts = [];

    /// <summary>The turn of the last view.</summary>
    private int _turn;

    /// <summary>Whether a view has been shown yet.</summary>
    private bool _hasView;

    /// <summary>Whether the viewer is Ready.</summary>
    private bool _ready;

    /// <summary>Whether this seat is a party of the battle in progress, so its messages go out with the next beat.</summary>
    private bool _withBeat;

    /// <summary>Whether anyone can message or be read.</summary>
    private bool _messagingAvailable = true;

    /// <summary>The text that was staged and its recipient, until a view proves that it landed.</summary>
    private (SeatId? To, string Text)? _pending;

    /// <summary>Whether the panel must be drawn again.</summary>
    private bool _dirty = true;

    /// <summary>Adds the panel to the match screen.</summary>
    /// <remarks>
    /// <para>Purpose: The panel lies over the minimap and the scale and under the selection panel, the toast and the popups, as the reference's layers do.</para>
    /// <para>When to use: When the match screen is built.</para>
    /// <para>Expected outcome: A hidden panel with its events joined.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match screen.</param>
    /// <param name="session">The session.</param>
    /// <param name="endScreenShowing">Tells whether the result screen or an end dialog shows.</param>
    public MatchChat(MatchChrome chrome, IMatchSession session, Func<bool> endScreenShowing)
    {
        _chrome = chrome;
        _session = session;
        _endScreenShowing = endScreenShowing;
        _panel.AddToGroup(MapCovers.Group);
        chrome.AddChild(_panel);
        chrome.MoveChild(_panel, chrome.ScaleBar.GetIndex() + 1);
        _panel.TabChosen += key =>
        {
            _state = _state.Choose(key);
            _dirty = true;
        };
        _panel.UnfoldToggled += unfolded =>
        {
            _state = _state.SetUnfolded(unfolded);
            _dirty = true;
        };
        _panel.StageRequested += (text, tab) =>
        {
            _pending = (tab.Seat, text);
            _session.StageMessage(_turn, tab.Seat, text);
        };
        _panel.CancelRequested += tab => _session.CancelMessage(_turn, tab.Seat);
        _panel.EditRequested += Edit;
    }

    /// <summary>Learns the sides, the drafts and the viewer's state.</summary>
    /// <remarks>
    /// <para>Purpose: Tabs, names, recipients and drafts come from the view. A draft that holds the text just staged proves that the stage landed, and the field is cleared.</para>
    /// <para>When to use: Each time a view is shown.</para>
    /// <para>Expected outcome: The panel follows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The side that looks, or null for an observer.</param>
    /// <param name="seats">The seats' status for this view.</param>
    public void OnView(GameMap map, MatchView view, SeatId? viewer, ImmutableArray<SeatStatus> seats)
    {
        _hasView = true;
        _turn = view.TurnNumber;
        _state = _state.WithSides(ChatSides.From(map, view, viewer));
        _drafts = view.Diplomacy.Drafts.IsDefault ? [] : view.Diplomacy.Drafts;
        _withBeat = viewer is { } party && view.ActiveBattle is { } fight && (fight.Lead.Seat == party || fight.Opposing.Seat == party);
        _ready = view.ActiveBattle is null && viewer is { } seat && !seats.IsDefault && seats.Any(status => status.Seat == seat && status.Phase == SeatPhase.Ready);
        _messagingAvailable = ChatVisibility.MessagingAvailable(view.Settings.Diplomacy.AiMessages, view.Seats.Any(summary => summary.Kind == SeatKind.Human && summary.Knockout is null));
        if (_pending is { } pending && ChatDraftEcho.Holds(_drafts, pending.To, pending.Text))
        {
            _panel.ClearFieldIf(pending.Text);
            _pending = null;
        }

        _dirty = true;
    }

    /// <summary>Takes in an update of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Only the lines of the host matter here. The host has already chosen what this seat may read, so every line is kept.</para>
    /// <para>When to use: For each update the match screen reads.</para>
    /// <para>Expected outcome: The history and the unread counts follow the lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update, which may be null.</param>
    public void Take(ClientUpdate? update)
    {
        if (update is MessagesArrived arrived)
        {
            _state = _state.Take(arrived.IsRestart, arrived.Messages.Select(line => new ChatMessage(line.From, line.To, line.Text, line.TurnNumber) { InBattle = line.InBattle, FromStandIn = line.FromStandIn }));
            _dirty = true;
        }
    }

    /// <summary>Shows or hides the panel, draws it when something changed and places it.</summary>
    /// <remarks>
    /// <para>Purpose: Playback, the toast, automatic turns, an end screen and a match with nobody to message hide the panel.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The panel is drawn only for a change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="busy">Whether a turn is being played back or waits to be.</param>
    public void Process(bool busy)
    {
        bool show = ChatVisibility.ShouldShow(new ChatVisibilityInput
        {
            MatchOnScreen = _hasView,
            PlaybackRunning = busy,
            MapToastShowing = _chrome.ReportToast.Visible,
            AutoAdvance = _chrome.AutoAdvanceTicked,
            EndScreenShowing = _endScreenShowing(),
            MessagingAvailable = _messagingAvailable,
        });
        if (_panel.Visible != show)
        {
            _panel.Visible = show;
        }

        if (_dirty)
        {
            _dirty = false;
            _panel.Show(_state.Content(_drafts, _ready, _withBeat));
        }

        if (show)
        {
            _panel.Place(_chrome.ConsoleLeft(), _chrome.Size, _chrome.Minimap.ObstacleRight);
        }
    }

    /// <summary>Frees the panel.</summary>
    /// <remarks>
    /// <para>Purpose: The panel is a node that this class made.</para>
    /// <para>When to use: When the match screen is freed.</para>
    /// <para>Expected outcome: The panel is queued for freeing when it still exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        if (GodotObject.IsInstanceValid(_panel))
        {
            _panel.QueueFree();
        }
    }

    /// <summary>Takes a draft back into the field.</summary>
    /// <remarks>
    /// <para>Purpose: Edit cancels the draft at the host, chooses its tab and puts its text in the field with the caret at the end.</para>
    /// <para>When to use: When Edit is pressed on a staged line.</para>
    /// <para>Expected outcome: The draft is gone and the field holds its text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The draft's tab.</param>
    private void Edit(ChatTabKey tab)
    {
        MessageDraft? draft = _drafts.FirstOrDefault(candidate => candidate.To == tab.Seat);
        if (draft is null)
        {
            return;
        }

        _state = _state.Choose(tab);
        _dirty = true;
        _session.CancelMessage(_turn, tab.Seat);
        _panel.SetFieldText(draft.Text);
    }
}
