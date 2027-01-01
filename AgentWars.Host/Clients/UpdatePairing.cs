using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Recordings;
using AgentWars.Core.Turns;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>Turns host messages into updates, and pairs each view with the playback of the turn before it.</summary>
/// <remarks>
/// <para>Purpose: A view of a later turn than the last one delivered waits until the playback of the turn before it has arrived, and both go out together. The first view has no playback. A view of the same turn goes out at once, without one. If a newer view arrives while one waits, the newer one takes its place. The end of the match always comes after its playback, so it takes the playback that is waiting, if any. The viewer and whether it observes come from the message itself, never from the last request, because the host may have changed them.</para>
/// <para>When to use: By <see cref="SeatClient"/>, from its reading loop only. It keeps state and is not thread-safe.</para>
/// <para>Expected outcome: Each message gives zero or one update.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UpdatePairing
{
    /// <summary>The turn of the last view that was delivered, or zero.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a first view, a view of the same turn and a view of a later turn apart.</para>
    /// <para>When to use: By <see cref="Accept"/>.</para>
    /// <para>Expected outcome: Zero before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _delivered;

    /// <summary>The newest playback that no view has used yet.</summary>
    /// <remarks>
    /// <para>Purpose: A playback may arrive before the view that follows it.</para>
    /// <para>When to use: By <see cref="Accept"/>.</para>
    /// <para>Expected outcome: Null when none is waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TurnPlayback? _playback;

    /// <summary>The sight lines that came with the playback that waits for its view.</summary>
    private ImmutableArray<SightBeam> _sights = [];

    /// <summary>The hexes lost without a fight that came with the playback that waits for its view.</summary>
    private ImmutableArray<HexCell> _lost = [];

    /// <summary>The view that waits for the playback before it.</summary>
    /// <remarks>
    /// <para>Purpose: A view can arrive before its playback, because the host sends a view of the newest state in the place where an older one was queued.</para>
    /// <para>When to use: By <see cref="Accept"/>.</para>
    /// <para>Expected outcome: Null when none waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ViewArrived? _held;

    /// <summary>Takes one message from the host.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the pairing rules.</para>
    /// <para>When to use: For each message, in the order that they arrive.</para>
    /// <para>Expected outcome: The update to deliver, or null when the message is held or has nothing to deliver.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message.</param>
    public ClientUpdate? Accept(HostMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        GameLog.Trace("Pairing a {0}", message.GetType().Name);
        return message switch
        {
            SeatViewUpdate seat => OnView(new ViewArrived(seat.View, seat.View.Seat, false, seat.Seats, null) { CanChangeOptions = seat.CanChangeOptions, Births = seat.Births }),
            ObserverViewUpdate observer => OnView(new ViewArrived(observer.View, observer.ViewAs, true, observer.Seats, null) { CanChangeOptions = observer.CanChangeOptions, Reports = observer.Reports, Births = observer.Births }),
            TurnPlayed played => OnPlayback(played),
            MatchEnded ended => OnEnd(ended),
            MessagesUpdate messages => new MessagesArrived(messages.IsRestart, messages.Messages),
            CommanderWordsUpdate words => new CommanderWordsArrived(words.IsRestart, words.Lines),
            RelationsUpdate relations => new RelationsArrived(relations.IsRestart, relations.Records()),
            BattleOfferUpdate offer => new BattleOffered(offer.TurnNumber, offer.Offered) { WorldMapOnly = offer.WorldMapOnly },
            BattleUpdate battle => new BattleArrived(battle.View, battle.Notice, battle.Playback) { Final = battle.Final },
            StatisticsUpdate statistics => new StatisticsArrived(statistics.IsRestart, statistics.Records()),
            RequestRejected rejected => new RequestRefused(rejected.Reason, rejected.Detail),
            SeatToken token => new SeatTokenArrived(token.Seat, token.Token),
            Goodbye goodbye => new GoodbyeArrived(goodbye.Reason),
            ClockUpdate clock => new ClockChanged(clock.Clock, TimeSpan.FromMilliseconds(clock.TotalMilliseconds), TimeSpan.FromMilliseconds(clock.RemainingMilliseconds), clock.Running),
            SendNow now => new SendNowArrived(now.Clock, now.Number),
            OrdersDropped dropped => new OrdersDroppedArrived(dropped.Clock, dropped.Problems),
            LobbyStateUpdate lobby => new LobbyChanged(lobby),
            LobbyChatUpdate chat => new LobbyChatArrived(chat.IsRestart, chat.Lines),
            MatchStarting starting => new MatchStarted(starting.MapId, starting.Seat),
            PauseUpdate pause => new PauseChanged(pause),
            PlayersUpdate players => new PlayersChanged(players),
            CommanderStatusUpdate status => new CommanderStatusArrived(status.Rows),
            ReplayTimelineUpdate timeline => new ReplayTimelineArrived(timeline),
            ReplayTurnsUpdate turns => new ReplayTurnsArrived(turns),
            ReplayStepUpdate step => new ReplayStepArrived(step),
            ReplayBeatsUpdate beats => new ReplayBeatsArrived(beats),
            ReplayBeatUpdate beat => new ReplayBeatArrived(beat),
            _ => null,
        };
    }

    /// <summary>Takes a view.</summary>
    /// <remarks>
    /// <para>Purpose: Delivers it, or holds it until its playback arrives.</para>
    /// <para>When to use: By <see cref="Accept"/>.</para>
    /// <para>Expected outcome: The update to deliver, or null when the view is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view as an update with no playback.</param>
    private ViewArrived? OnView(ViewArrived view)
    {
        int turn = view.View.TurnNumber;
        if (_delivered == 0 || turn <= _delivered)
        {
            _held = null;
            return Deliver(view, null);
        }

        if (_playback is { } playback && playback.TurnNumber == turn - 1)
        {
            ImmutableArray<SightBeam> sights = _sights;
            ImmutableArray<HexCell> lost = _lost;
            _playback = null;
            _sights = [];
            _lost = [];
            _held = null;
            return Deliver(view, playback, sights, lost);
        }

        _held = view;
        return null;
    }

    /// <summary>Takes a playback.</summary>
    /// <remarks>
    /// <para>Purpose: Delivers the view that waits for it, or keeps it for the view that follows.</para>
    /// <para>When to use: By <see cref="Accept"/>.</para>
    /// <para>Expected outcome: The update to deliver, or null when the playback is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="played">The message.</param>
    private ViewArrived? OnPlayback(TurnPlayed played)
    {
        TurnPlayback playback = played.Playback;
        if (_held is { } held && held.View.TurnNumber == playback.TurnNumber + 1)
        {
            _held = null;
            return Deliver(held, playback, played.Sights, played.LostHexes);
        }

        _playback = playback;
        _sights = played.Sights;
        _lost = played.LostHexes;
        return null;
    }

    /// <summary>Takes the end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the playback that waits, and drops any view that waits, because the final view replaces it.</para>
    /// <para>When to use: By <see cref="Accept"/>.</para>
    /// <para>Expected outcome: The final update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ended">The message.</param>
    private MatchFinished OnEnd(MatchEnded ended)
    {
        TurnPlayback? playback = _playback;
        ImmutableArray<SightBeam> sights = _sights.IsDefault ? [] : _sights;
        ImmutableArray<HexCell> lost = _lost.IsDefault ? [] : _lost;
        _playback = null;
        _sights = [];
        _lost = [];
        _held = null;
        return new MatchFinished(ended.FinalView, ended.IsObserver ? ended.ViewAs : ended.FinalView.Seat, ended.IsObserver, playback) { Reports = ended.Reports, Births = ended.Births, Sights = sights, LostHexes = lost };
    }

    /// <summary>Delivers a view with a playback.</summary>
    /// <remarks>
    /// <para>Purpose: Records the turn that was delivered.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: The view with the playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="playback">The playback, or null.</param>
    /// <param name="sights">The sight lines, or default for none.</param>
    /// <param name="lost">The hexes lost without a fight, or default for none.</param>
    private ViewArrived Deliver(ViewArrived view, TurnPlayback? playback, ImmutableArray<SightBeam> sights = default, ImmutableArray<HexCell> lost = default)
    {
        _delivered = Math.Max(_delivered, view.View.TurnNumber);
        return view with { Playback = playback, Sights = sights.IsDefault ? [] : sights, LostHexes = lost.IsDefault ? [] : lost };
    }
}
