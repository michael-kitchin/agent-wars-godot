using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Players;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Keeps the Players tab, the drop question and the leave questions of a match between computers.</summary>
/// <remarks>
/// <para>Purpose: Gathers the host's players, pause and commander messages and each view into one <see cref="PlayersFeed"/>, draws what <see cref="PlayersFeedModel"/> says, and sends the person's presses to the host. It decides nothing itself. The host decides whether a press is allowed.</para>
/// <para>When to use: Built by <see cref="PlayedMatch"/> for a hosted or joined session only. Solo play never builds it.</para>
/// <para>Expected outcome: The Players tab shows who is there and what the person in control may do. A question about a dropped player opens a dialog that blocks nothing. The door can be opened again from the tab.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchPlayers : Node
{
    /// <summary>The match's chrome, which holds the tab and takes the dialogs.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>The session whose client sends the controls.</summary>
    private readonly SeatRequestSession _session;

    /// <summary>The host's computer's facts, or null on a guest's.</summary>
    private readonly NetworkPlay? _network;

    /// <summary>The confirmation of Remove player and Release seat.</summary>
    private readonly ConfirmDialog _confirm = new();

    /// <summary>The question about a dropped player.</summary>
    private readonly DropDialog _drop = new();

    /// <summary>The dialog that opens the door again.</summary>
    private readonly OpenToPlayersDialog _doorDialog = new();

    /// <summary>Runs the door, on the hosting computer.</summary>
    private readonly HostDoor? _door;

    /// <summary>What the console shows now.</summary>
    private PlayersFeed _feed;

    /// <summary>What was drawn last, so that a frame with no news draws nothing.</summary>
    private PlayersFeedView? _view;

    /// <summary>The address that other players join by, or null.</summary>
    private string? _address;

    /// <summary>The state of the door when it was last shown, to follow a door that another part changed.</summary>
    private (bool Open, int Port) _doorShown = (false, 0);

    /// <summary>The action that the confirmation is for.</summary>
    private Action? _pending;

    /// <summary>Whether each seat's person is here, away or never came, from the newest players message.</summary>
    private ImmutableDictionary<int, SeatPresence> _presence = ImmutableDictionary<int, SeatPresence>.Empty;

    /// <summary>The whole second of the client's clock at the last draw, so a row that shows a time is drawn again each second.</summary>
    private long _shownSecond = -1;

    /// <summary>Whether the feed changed since the last draw.</summary>
    private bool _dirty = true;

    /// <summary>Builds the feed and wires the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the Players tab on and connects its events.</para>
    /// <para>When to use: Once, when the match's interface is built.</para>
    /// <para>Expected outcome: The tab is enabled and the dialogs are children of the chrome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match's chrome.</param>
    /// <param name="session">The hosted or joined session.</param>
    /// <param name="network">What the hosting computer knows, or null for a guest.</param>
    public MatchPlayers(MatchChrome chrome, SeatRequestSession session, NetworkPlay? network)
    {
        Name = "MatchPlayers";
        _chrome = chrome;
        _session = session;
        _network = network;
        bool hosting = session is HostingMatchSession;
        _feed = new PlayersFeed([], [], [], new PlayersFeedPause(false, [], false, false), new PlayersFeedContext { OwnSeat = null, Hosting = hosting, YouControl = hosting, Dedicated = false, DoorOpen = false, JoinAddress = GuestAddress(session), Turn = 0, InBattle = false, StandIn = null, StandInUnknown = !hosting });
        chrome.AddChild(_confirm);
        chrome.AddChild(_drop);
        chrome.AddChild(_doorDialog);
        chrome.Presence = seat => _presence.GetValueOrDefault(seat.Number, SeatPresence.Present);
        chrome.Console.UsePlayers();
        PlayersTab tab = chrome.Console.Players;
        tab.WaitToggled += (seat, wait) => Send(client => client.Controls.WaitForPlayerAsync(new SeatId(seat), wait));
        tab.ReleasePressed += AskRelease;
        tab.RemovePressed += AskRemove;
        tab.HandToAiPressed += AskHandToAi;
        tab.AnswerPressed += _ => _drop.Reopen();
        tab.ControlPressed += Pressed;
        _drop.Answered += (seat, kind) => Send(client => client.Controls.AnswerDropAsync(new SeatId(seat), kind switch
        {
            DropAnswerKind.Wait => DropAnswer.Wait,
            DropAnswerKind.StandIn => DropAnswer.StandIn,
            _ => DropAnswer.StandingOrders,
        }));
        _confirm.Confirmed += () =>
        {
            Action? act = _pending;
            _pending = null;
            act?.Invoke();
        };
        if (session is HostingMatchSession hosted && network is not null)
        {
            _door = new HostDoor(_doorDialog, () => hosted, network.ThisComputerOnly, addresses =>
            {
                _address = addresses.Count > 0 ? addresses[0] : null;
                _dirty = true;
            });
            _door.Connect();
        }
    }

    /// <summary>The kind of question that the game menu asks when the player leaves or quits.</summary>
    /// <remarks>
    /// <para>Purpose: A guest keeps its seat, and a host with guests ends the match for them.</para>
    /// <para>When to use: When the game menu opens a confirmation.</para>
    /// <para>Expected outcome: Guest, HostWithGuests or Solo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LeaveKind Leave => PlayersFeedModel.LeaveOf(_feed);

    /// <summary>What the console shows now, which the banner strip reads for who dropped and whom the match waits for.</summary>
    /// <remarks>
    /// <para>Purpose: One feed serves the tab and the banners.</para>
    /// <para>When to use: Each frame, by the banner strip.</para>
    /// <para>Expected outcome: The newest feed. The reference changes when a message changes it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayersFeed Feed => _feed;

    /// <summary>Asks the host to stop waiting for every player that the match waits for.</summary>
    /// <remarks>
    /// <para>Purpose: The Stop waiting button of the banner does what the Players tab's switch does for each waited seat.</para>
    /// <para>When to use: When the banner's button is pressed. The host decides whether this client may.</para>
    /// <para>Expected outcome: One request for each seat that the pause names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void StopWaiting()
    {
        foreach (int seat in _feed.Pause.Seats)
        {
            Send(client => client.Controls.WaitForPlayerAsync(new SeatId(seat), false));
        }
    }

    /// <summary>Opens the question about a dropped player again.</summary>
    /// <remarks>
    /// <para>Purpose: The banner's Answer button does what the row's Answer button does.</para>
    /// <para>When to use: When the banner's button is pressed.</para>
    /// <para>Expected outcome: The drop dialog opens if a question is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ReopenQuestion() => _drop.Reopen();

    /// <summary>Takes the updates that this feed is made of.</summary>
    /// <remarks>
    /// <para>Purpose: Players, pause and commander status messages change the tab.</para>
    /// <para>When to use: By the update reader for each update.</para>
    /// <para>Expected outcome: True when the update was one of these three, so the reader does not pass it on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool Take(ClientUpdate update)
    {
        switch (update)
        {
            case PlayersChanged changed:
                _feed = _feed with
                {
                    Humans = PlayersAdapter.Humans(changed.Players),
                    Context = _feed.Context with { YouControl = changed.Players.YouControl, Dedicated = changed.Players.Dedicated },
                };
                _presence = PlayersAdapter.Presences(changed.Players);
                _chrome.RefreshSeats();
                break;
            case PauseChanged paused:
                _feed = _feed with { Pause = PlayersAdapter.Pause(paused.Pause) };
                break;
            case CommanderStatusArrived status:
                _feed = _feed with { Commanders = PlayersAdapter.Commanders(status.Rows) };
                _dirty = true;
                return false;
            default:
                return false;
        }

        _dirty = true;
        return true;
    }

    /// <summary>Takes a new view.</summary>
    /// <remarks>
    /// <para>Purpose: The seats, the turn and this client's own seat come from the view.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: The feed follows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">This client's seat, or null.</param>
    /// <param name="inBattle">Whether a tactical battle is on screen.</param>
    public void OnView(GameMap map, MatchView view, SeatId? viewer, bool inBattle)
    {
        _feed = _feed with
        {
            Seats = PlayersAdapter.Seats(map, view),
            Context = _feed.Context with { OwnSeat = viewer?.Number, Turn = view.TurnNumber, InBattle = inBattle },
        };
        _dirty = true;
    }

    /// <summary>Follows the door, draws what changed and runs the door's requests.</summary>
    /// <remarks>
    /// <para>Purpose: The door can be opened or closed from the lobby's dialog or the tab, so the feed reads the hosted game's own state.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The tab, the dialog and the console header follow the feed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_session is HostingMatchSession { Game: var game } && _door is not null)
        {
            _door.Tick();
            if (!_door.IsBusy && _doorShown != (game.IsOpen, game.Port))
            {
                _doorShown = (game.IsOpen, game.Port);
                _door.Show(game.IsOpen, game.Port);
            }
        }

        string? standIn = _network?.StandIn();
        bool open = _session is HostingMatchSession { Game.IsOpen: true };
        PlayersFeedContext context = _feed.Context;
        if (context.StandIn != standIn || context.DoorOpen != open || context.JoinAddress != (_session is HostingMatchSession ? _address : context.JoinAddress))
        {
            _feed = _feed with { Context = context with { StandIn = standIn, DoorOpen = open, JoinAddress = _session is HostingMatchSession ? _address : context.JoinAddress } };
            _dirty = true;
        }

        long second = System.Environment.TickCount64 / 1000;
        if (second != _shownSecond && (_feed.Humans.Any(human => human.AwayStartedAtMilliseconds is not null && human.Presence == AgentWars.Presentation.Lobby.LobbyPresenceInput.Away) || _feed.Commanders.Any(commander => commander.ConsultedAtMilliseconds is not null)))
        {
            _dirty = true;
        }

        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        _shownSecond = second;
        PlayersFeedView view = PlayersFeedModel.Of(_feed, System.Environment.TickCount64);
        _view = view;
        _chrome.Console.Players.Show(view.Tab, view.DropSeat);
        _chrome.Console.SetPlayersSubtitle(PlayersTab.Subtitle(view.Tab));
        _drop.Follow(view.Drop, view.DropSeat);
    }

    private static string? GuestAddress(SeatRequestSession session)
    {
        if (session is not JoinedMatchSession joined)
        {
            return null;
        }

        AgentWars.Core.Network.HostAddress address = joined.Connection.Address;
        string host = address.Host.Contains(':', StringComparison.Ordinal) ? $"[{address.Host}]" : address.Host;
        return address.Port == AgentWars.Core.Network.HostAddress.DefaultPort ? address.Host : $"{host}:{address.Port}";
    }

    private void Pressed(PlayersControlKind kind)
    {
        switch (kind)
        {
            case PlayersControlKind.CopyJoinAddress:
                if (_feed.Context.JoinAddress is { } address)
                {
                    DisplayServer.ClipboardSet(address);
                    _chrome.Toast("Join address copied");
                }

                break;
            case PlayersControlKind.OpenToPlayers:
            case PlayersControlKind.StopLettingIn:
                _doorDialog.Open();
                break;
            default:
                break;
        }
    }

    private void AskRemove(int seat) => Confirm(RemovePlayerText.RemoveRow(RowOf(seat)), client => client.Controls.RemovePlayerAsync(new SeatId(seat)));

    private void AskRelease(int seat) => Confirm(RemovePlayerText.ReleaseRow(RowOf(seat)), client => client.Controls.ReleaseSeatAsync(new SeatId(seat)));

    private void AskHandToAi(int seat) => Confirm(HandToAiText.ForRow(RowOf(seat)), client => client.Controls.HandSeatToAiAsync(new SeatId(seat)));

    private PlayersRowView? RowOf(int seat) => _view?.Tab.Rows.FirstOrDefault(candidate => candidate.Seat == seat);

    private void Confirm(ConfirmText text, Func<SeatClient, Task> send)
    {
        _pending = () => Send(send);
        _confirm.Ask(text.Heading, text.Body, text.ConfirmLabel);
    }

    private void Send(Func<SeatClient, Task> send) => JoinedLobby.Send(_session, send);
}
