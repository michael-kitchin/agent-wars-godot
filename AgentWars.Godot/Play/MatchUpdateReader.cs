using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Battles;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Network;

namespace AgentWars.Godot.Play;

/// <summary>Where the updates of a match go on the screen.</summary>
/// <remarks>
/// <para>Purpose: Names the parts of the match screen that an update can reach, so that <see cref="MatchUpdateReader"/> needs one argument for them.</para>
/// <para>When to use: Built once, at the end of the match screen's setup, when every part exists.</para>
/// <para>Expected outcome: Every part is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record UpdateSinks
{
    /// <summary>The window of what the commanders say.</summary>
    public required MatchMessages Messages { get; init; }

    /// <summary>The chat panel.</summary>
    public required MatchChat Chat { get; init; }

    /// <summary>The cards of the commanders.</summary>
    public required MatchCommanders Commanders { get; init; }

    /// <summary>The data of the charts dialog.</summary>
    public required MatchCharts ChartData { get; init; }

    /// <summary>The charts dialog.</summary>
    public required ChartsHost Charts { get; init; }

    /// <summary>The match's battle state apart from the battle host.</summary>
    public required MatchBattles MatchBattles { get; init; }

    /// <summary>The battles that the match tells this client about, which also queue the views.</summary>
    public required BattleHost Battles { get; init; }

    /// <summary>The interface over the match.</summary>
    public required MatchChrome Chrome { get; init; }

    /// <summary>The replay of past turns, which takes its answers and holds battle updates back while it is on.</summary>
    public required LiveReplay Replay { get; init; }

    /// <summary>The Players tab's feed, or null in solo play.</summary>
    public MatchPlayers? Players { get; init; }

    /// <summary>The banner strip, the clock pill and the end of a connection, or null in solo play.</summary>
    /// <remarks>
    /// <para>Purpose: Clock, send-now, drop and goodbye updates go to it.</para>
    /// <para>When to use: Read by <see cref="MatchUpdateReader"/>.</para>
    /// <para>Expected outcome: Null for a match in this process alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchWaiting? Waiting { get; init; }
}

/// <summary>Reads the updates of a match session and hands each one to the part of the screen that it is for.</summary>
/// <remarks>
/// <para>Purpose: Takes every update that waits and builds a board for each view, in order. The playback runner shows them. It also keeps what the screen must know about the match's end.</para>
/// <para>When to use: <see cref="PlayedMatch"/> calls <see cref="Read"/> from <c>_Process</c>, on the main thread.</para>
/// <para>Expected outcome: Each view is queued behind the ones before it. Nothing here touches a node from another thread.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="session">The match's session.</param>
/// <param name="map">The match's map.</param>
/// <param name="sinks">The parts of the screen.</param>
internal sealed class MatchUpdateReader(IMatchSession session, GameMap map, UpdateSinks sinks)
{
    /// <summary>The seats of the newest view that has arrived, whether or not it is shown yet.</summary>
    private ImmutableArray<SeatStatus> _queuedSeats = [];

    /// <summary>The first update of a match after this one, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A match between computers goes on in a new lobby over the same connection, and a guest who was away may find the next match running already. The screen must hand its session back, with this update first and every later one behind it, so that the lobby flow reads them.</para>
    /// <para>When to use: Poll after <see cref="Read"/>.</para>
    /// <para>Expected outcome: The first lobby state that arrives, or the first view of another match of a joined session. Reading stops there, so nothing after it is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClientUpdate? HandedBack { get; private set; }

    /// <summary>The newest turn that arrived, or 0.</summary>
    private int _newestTurn;

    /// <summary>Tells whether a view belongs to another match than this screen shows.</summary>
    /// <param name="view">The view.</param>
    /// <param name="isFinal">Whether it is the end of a match.</param>
    private bool IsAnotherMatch(AgentWars.Core.Views.MatchView view, bool isFinal) =>
        session is JoinedMatchSession && AnotherMatchRule.Starts(map.Profile.Id, _newestTurn, MatchEnded, view.MapId, view.TurnNumber, isFinal);

    /// <summary>The host's sentence about why it ended the connection, when it said.</summary>
    private string? _goodbye;

    /// <summary>The reason of the host's goodbye, or null.</summary>
    private GoodbyeReason? _goodbyeReason;

    /// <summary>Whether the match has reached its end, after which its connection may close without an error.</summary>
    public bool MatchEnded { get; private set; }

    /// <summary>Whether the connection to the host closed for good.</summary>
    public bool ConnectionEnded => _ended && session.Link is not { Stage: not RemoteStage.Ended };

    /// <summary>Why the connection ended for good, or null while it has not.</summary>
    public AgentWars.Presentation.Players.ConnectionEndCause? EndCause => ConnectionEnded && session.Link is { } link ? AgentWars.Godot.Net.WaitingAdapter.EndCause(link, _goodbyeReason) : null;

    /// <summary>Whether a close was read. A retry by hand makes <see cref="ConnectionEnded"/> false again while the link is up.</summary>
    private bool _ended;

    /// <summary>Queues every view and finished match that waits.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the session's updates to the screen, one by one.</para>
    /// <para>When to use: From <c>_Process</c>.</para>
    /// <para>Expected outcome: Each view is queued behind the ones before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Read()
    {
        while (HandedBack is null && session.TryRead(out ClientUpdate? update))
        {
            Handle(update!);
        }
    }

    /// <summary>Hands an update that waited back to the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The replay holds the battle updates that arrive while it is on, and gives them back in their order at the leave.</para>
    /// <para>When to use: By the replay, after it is off.</para>
    /// <para>Expected outcome: The update goes where <see cref="Read"/> would have sent it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public void Release(ClientUpdate update) => Handle(update);

    /// <summary>Hands one update to the part of the screen that it is for.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that decides where an update goes.</para>
    /// <para>When to use: By <see cref="Read"/> and <see cref="Release"/>.</para>
    /// <para>Expected outcome: Each view is queued behind the ones before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    private void Handle(ClientUpdate update)
    {
        switch (update)
        {
            case ViewArrived arrived when IsAnotherMatch(arrived.View, false):
            case MatchFinished { View: var other } when IsAnotherMatch(other, true):
                HandedBack = update;
                break;
            case ViewArrived arrived:
                _newestTurn = arrived.View.TurnNumber;
                _queuedSeats = arrived.Seats;
                sinks.Messages.EndHistory();
                sinks.MatchBattles.NoteArrived(arrived.View.TurnNumber);
                sinks.Battles.Note(arrived.View, arrived.Seats, arrived.Viewer, arrived.IsObserving, arrived.Births);
                sinks.Battles.Queue(new PlaybackRunner.PendingView(MapBoard.Create(map, arrived.View, arrived.Viewer, arrived.IsObserving, HiredOf(arrived.Births)), arrived.View, arrived.Seats, arrived.Viewer, arrived.Playback) { Reports = arrived.Reports, Births = arrived.Births, CanChangeOptions = arrived.CanChangeOptions, Sights = arrived.Sights, LostHexes = arrived.LostHexes });
                if (sinks.Battles.Active)
                {
                    // A battle keeps world views back until it closes, but the chat's drafts, turn and beat must follow each view, or a staged line never shows.
                    sinks.Chat.OnView(map, arrived.View, arrived.IsObserving ? null : arrived.Viewer, arrived.Seats);
                }

                break;
            case MatchFinished finished:
                _newestTurn = finished.View.TurnNumber;
                MatchEnded = true;
                sinks.Battles.Note(finished.View, default, finished.Viewer, finished.IsObserving, finished.Births);
                sinks.Battles.Queue(new PlaybackRunner.PendingView(MapBoard.Create(map, finished.View, finished.Viewer, finished.IsObserving, HiredOf(finished.Births)), finished.View, _queuedSeats, finished.Viewer, finished.Playback) { Reports = finished.Reports, Births = finished.Births, Sights = finished.Sights, LostHexes = finished.LostHexes });
                break;
            case LobbyChanged lobby:
                // A player who was away when the match ended and comes back after New match gets the lobby and never the end.
                HandedBack = lobby;
                break;
            case RelationsArrived or StatisticsArrived:
                sinks.ChartData.Take(update);
                sinks.Charts.MarkChanged();
                break;
            case CommanderStatusArrived status:
                sinks.Commanders.Take(status);
                sinks.Players?.Take(status);
                break;
            case PlayersChanged or PauseChanged:
                sinks.Players?.Take(update);
                break;
            case ReplayTimelineArrived or ReplayStepArrived or ReplayBeatsArrived or ReplayBeatArrived:
                sinks.Replay.Take(update);
                break;
            case BattleOffered or BattleArrived when sinks.Replay.Holds(update):
                break;
            case BattleOffered or BattleArrived:
                sinks.Messages.EndHistory();
                sinks.MatchBattles.Take(update);
                sinks.Battles.Take(update);
                break;
            case RequestRefused refused:
                GameLog.Info("A request was refused: {0}", refused.Detail);
                if (!sinks.Battles.Refused(refused) && !sinks.Chrome.Options.Refused(refused.Detail))
                {
                    sinks.Chrome.Toast(refused.Detail);
                }

                break;
            case ClockChanged or SendNowArrived or OrdersDroppedArrived:
                sinks.Waiting?.Take(update!);
                break;
            case GoodbyeArrived goodbye:
                _goodbye = RemoteTexts.ForStopped(goodbye.Reason);
                _goodbyeReason = goodbye.Reason;
                sinks.Waiting?.Take(goodbye);
                break;
            case ConnectionClosed:
                GameLog.Info("The match connection closed");
                _ended = true;
                if (MatchEnded)
                {
                    break;
                }

                if (sinks.Waiting is { } waiting)
                {
                    waiting.Ended();
                }
                else
                {
                    sinks.Chrome.Ends.ShowStopped(_goodbye);
                }

                break;
            default:
                sinks.Messages.Take(update);
                sinks.Chat.Take(update);
                break;
        }
    }

    /// <summary>Names the units that the host says are hired.</summary>
    /// <remarks>
    /// <para>Purpose: The Forces readout leaves other sides' mercenaries out of a side's count, as Electron does.</para>
    /// <para>When to use: When a view is queued.</para>
    /// <para>Expected outcome: The hired units' numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="births">The host's birth records.</param>
    private static HashSet<AgentWars.Core.Units.UnitId> HiredOf(ImmutableArray<UnitBirth> births) =>
        births.IsDefaultOrEmpty ? [] : [.. births.Where(birth => birth.IsMercenary).Select(birth => birth.Unit)];
}
