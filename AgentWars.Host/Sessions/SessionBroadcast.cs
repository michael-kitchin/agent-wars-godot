using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions;

/// <summary>Sends views, playbacks and the end of the match to the clients.</summary>
/// <remarks>
/// <para>Purpose: One place decides who gets what: a seated client gets its own view, an observer gets the view it looks at, and an observer never gets a seat's message. It builds each view for one seat or for every side only, which is how fog is enforced.</para>
/// <para>When to use: By <see cref="HostSession"/>, on its one thread.</para>
/// <para>Expected outcome: Clients without a seat or an observing role get nothing. A client that reads slowly may get only the newest of several seat views.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match.</param>
/// <param name="claims">The seat claims.</param>
/// <param name="observers">The observers.</param>
internal sealed class SessionBroadcast(HostedMatch match, SeatClaims claims, Observers observers, OptionRequests options)
{
    /// <summary>Sends each client its own view.</summary>
    /// <remarks>
    /// <para>Purpose: Seated clients get a seat view and observers an observer view.</para>
    /// <para>When to use: After every change that other players can see.</para>
    /// <para>Expected outcome: A client that is both seated and observing gets the observer view only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="statuses">The public status of every seat.</param>
    public void SendViews(ImmutableArray<SeatStatus> statuses)
    {
        foreach ((SeatId seat, ClientConnection client) in claims.Holders)
        {
            if (!observers.Contains(client))
            {
                client.Send(SeatView(seat, statuses));
            }
        }

        foreach ((ClientConnection client, SeatId? viewAs) in observers.Watching)
        {
            client.Send(ObserverViewFor(client, viewAs, statuses));
        }
    }

    /// <summary>The battle clients were last told of, kept for its end.</summary>
    private Battle? _toldBattle;

    /// <summary>The battle, its parties, beat, cargo and viewer that each client that sees the hex was last sent.</summary>
    /// <remarks>
    /// <para>Purpose: A client gets the battle when it changes, and also when it first holds a seat or observes during a battle, as a player who reclaims a party's seat does. The parties change when a seat is handed to an AI commander.</para>
    /// <para>When to use: By <see cref="SendBattle"/>.</para>
    /// <para>Expected outcome: Cleared when the battle ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<ClientConnection, (BattleId Id, BattleParties Parties, int Beat, string Cargo, SeatId? Viewer)> _told = [];

    /// <summary>The battle, with its parties, that each client that does not see its hex was last told of.</summary>
    /// <remarks>
    /// <para>Purpose: Such a client gets the notice once, and again only when the parties change, so that the number of updates does not tell it how many beats were played or when a party edited its cargo.</para>
    /// <para>When to use: By <see cref="SendBattle"/>.</para>
    /// <para>Expected outcome: Cleared when the battle ends. A client that sees the hex has no entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<ClientConnection, (BattleId Id, BattleParties Parties)> _noticed = [];

    /// <summary>Sends the battle in progress, and the end of one that has passed, by what each viewer may see.</summary>
    /// <remarks>
    /// <para>Purpose: A party and a watcher who sees the hex get the view and the beat's playback. Any other client gets only the notice of the sides and continents, and the end. Fog stays out of a battle, and a hidden hex stays hidden.</para>
    /// <para>When to use: After every change that clients can see. It sends nothing to a client that already has the battle as it is.</para>
    /// <para>Expected outcome: One update to each client that sees the hex for each new beat, battle start, battle end, slot edit and change of the parties, and when it first holds a seat or observes during the battle, and to any other client with a role one update at the start, when the parties change or when it stops seeing the hex, and one at the end. The update of a slot edit or of new parties carries no playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SendBattle()
    {
        Battle? now = match.State.Battle;
        if (_toldBattle is { } passed && (now is null || now.Id != passed.Id))
        {
            SendEnd(passed);
            _toldBattle = null;
            _told.Clear();
            _noticed.Clear();
        }

        if (now is null)
        {
            return;
        }

        _toldBattle = now;
        string cargo = string.Join(',', now.SubUnits.Where(unit => unit.EmbarkedOn is not null).Select(unit => $"{unit.Id}>{unit.EmbarkedOn}"));
        BeatPlayback? last = match.Battles.LastBeat is { } beat && beat.Battle == now.Id ? beat.Playback : null;
        foreach ((SeatId? viewer, ClientConnection client) in Audience())
        {
            var key = (now.Id, now.Parties, now.Beat, cargo, viewer);
            if (_told.TryGetValue(client, out var before) && before == key)
            {
                continue;
            }

            if (BattleViews.For(match.Map, match.State, viewer) is not { } sight)
            {
                continue;
            }

            if (sight.Sees)
            {
                _noticed.Remove(client);
            }
            else if (_noticed.TryGetValue(client, out var noticed) && noticed == (now.Id, now.Parties))
            {
                _told[client] = key;
                continue;
            }
            else
            {
                _noticed[client] = (now.Id, now.Parties);
            }

            // A slot edit changes who rides on what within a beat, and every party must see it before it commits. A handover changes the parties within a beat. The beat's playback is not sent again.
            bool sameBeat = _told.TryGetValue(client, out var told) && told.Id == now.Id && told.Beat == now.Beat;
            _told[client] = key;
            BeatPlayback? playback = sameBeat ? null : last;
            client.Send(new BattleUpdate(sight.View, sight.Notice, BattleViews.PlaybackFor(match.Map, match.State, now, viewer, playback)));
        }
    }

    private void SendEnd(Battle passed)
    {
        // The playback of beat N goes out with the battle at beat N + 1. It is new here only when the battle ended with beat N, so that the last
        // beat resolved is the one that was last told as planned. A battle that was left, or ended by the host, gives none of the three.
        ResolvedBeat? last = match.Battles.LastBeat is { } beat && beat.Battle == passed.Id && beat.Beat == passed.Beat ? beat : null;
        BattleNotice notice = BattleViews.Notice(match.Map, passed, true);
        ImmutableArray<DestroyedBattleParent> destroyed = match.Battles.LastEnd is { } ended && ended.Battle == passed.Id ? ended.Destroyed : [];
        foreach ((SeatId? viewer, ClientConnection client) in Audience())
        {
            bool sees = BattleViews.Sees(match.Map, match.State, passed, viewer);
            BattleNotice sent = last is not null && sees
                ? notice with { EndReason = last.EndReason, Winner = last.Winner }
                : notice;
            // A viewer that sees the hex is told of every unit, which includes any party. Another viewer is told only of its own.
            sent = sent with { Destroyed = [.. destroyed.Where(unit => sees || (viewer is { } seat && unit.Owner == Owner.Of(seat))).Select(unit => new DestroyedBattleUnit(unit.Id, unit.Owner, unit.Unit.Type, unit.DisplayName))] };
            BattleView? final = last is null ? null : BattleViews.Final(match.Map, match.State, passed, viewer);
            client.Send(new BattleUpdate(null, sent, BattleViews.PlaybackFor(match.Map, match.State, passed, viewer, last?.Playback)) { Final = final is null ? null : final with { EndReason = last!.EndReason } });
        }
    }

    private IEnumerable<(SeatId? Viewer, ClientConnection Client)> Audience() =>
        [
            .. claims.Holders.Where(pair => !observers.Contains(pair.Value)).Select(pair => ((SeatId?)pair.Key, pair.Value)),
            .. observers.Watching.Select(watch => (watch.ViewAs, watch.Client)),
        ];

    /// <summary>Sends each client what it may watch of the turn that resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat gets its own playback. An observer gets the playback that hides nothing, or that of the seat it watches as.</para>
    /// <para>When to use: Right after a turn resolves, before the new views and before the end of the match.</para>
    /// <para>Expected outcome: One <see cref="TurnPlayed"/> for each client that has a role.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SendPlaybacks()
    {
        if (match.LastResult is not { } result)
        {
            return;
        }

        foreach ((SeatId seat, ClientConnection client) in claims.Holders)
        {
            if (!observers.Contains(client) && result.Playbacks.FirstOrDefault(row => row.Seat == seat) is { } own)
            {
                client.Send(new TurnPlayed(own.Playback) { LostHexes = LostHexMarks.Of(result.Reports.Where(report => report.Seat == seat), match.State) });
            }
        }

        foreach ((ClientConnection client, SeatId? viewAs) in observers.Watching)
        {
            TurnPlayback? playback = viewAs is { } seat ? result.Playbacks.FirstOrDefault(row => row.Seat == seat)?.Playback : result.FullPlayback;
            if (playback is not null)
            {
                client.Send(new TurnPlayed(playback) { Sights = SightsFor(viewAs), LostHexes = LostHexMarks.Of(result.Reports.Where(report => viewAs is null || report.Seat == viewAs), match.State) });
            }
        }
    }

    /// <summary>Picks the sight lines that an observer may see.</summary>
    /// <remarks>
    /// <para>Purpose: Only an observer gets lines, and only while no active seat is human. One who views as a seat gets that seat's lines only.</para>
    /// <para>When to use: When the playbacks are sent to an observer.</para>
    /// <para>Expected outcome: Empty while a human plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewAs">The seat the observer views as, or null for the whole match.</param>
    private System.Collections.Immutable.ImmutableArray<AgentWars.Core.Recordings.SightBeam> SightsFor(SeatId? viewAs) =>
        match.State.Seats.Any(seat => seat.CountsAsHuman && seat.IsActive) ? [] : [.. match.LastSights.Where(beam => viewAs is null || beam.Seat == viewAs)];

    /// <summary>Sends the end of the match to each client.</summary>
    /// <remarks>
    /// <para>Purpose: A seated client gets its final view. An observer gets one message with the view it watches, also when its client holds a seat.</para>
    /// <para>When to use: Once, when the match has ended.</para>
    /// <para>Expected outcome: One <see cref="MatchEnded"/> for each client that has a role.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SendEnd()
    {
        foreach ((SeatId seat, ClientConnection client) in claims.Holders)
        {
            if (!observers.Contains(client))
            {
                MatchView final = match.ViewFor(seat);
                client.Send(new MatchEnded(final) { Births = match.Births.For(match.Map, match.State, final, seat) });
            }
        }

        foreach ((ClientConnection client, SeatId? viewAs) in observers.Watching)
        {
            MatchView final = ObserverView(viewAs);
            client.Send(new MatchEnded(final) { IsObserver = true, ViewAs = viewAs, Reports = ReportsFor(viewAs), Births = match.Births.For(match.Map, match.State, final, viewAs, true) });
        }
    }

    /// <summary>Makes the view update for a seated client.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that makes a seat's update, so every one says whether the client may change the options.</para>
    /// <para>When to use: Whenever a seat is sent its view.</para>
    /// <para>Expected outcome: The seat's view, with the flag set for the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat the client holds.</param>
    /// <param name="statuses">The public status of each seat.</param>
    public SeatViewUpdate SeatView(SeatId seat, ImmutableArray<SeatStatus> statuses)
    {
        MatchView view = match.ViewFor(seat);
        return new(view, statuses) { CanChangeOptions = options.MayChange(seat), BattlePaused = claims.BattleWaitsForReturn(match.State.Battle), Births = match.Births.For(match.Map, match.State, view, seat) };
    }

    /// <summary>Makes the view update for an observer.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that makes an observer's update, so every one says whether the client may change the options. A knocked-out host seat that observes still holds its seat.</para>
    /// <para>When to use: Whenever an observer is sent a view.</para>
    /// <para>Expected outcome: The view of the side it watches as, or of every side, with the flag set for the holder of the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The observing client.</param>
    /// <param name="viewAs">The side it watches as, or null for every side.</param>
    /// <param name="statuses">The public status of each seat.</param>
    public ObserverViewUpdate ObserverViewFor(ClientConnection client, SeatId? viewAs, ImmutableArray<SeatStatus> statuses)
    {
        MatchView view = ObserverView(viewAs);
        ImmutableArray<UnitBirth> births = match.Births.For(match.Map, match.State, view, viewAs, true);
        if (ServiceRecordAccess.IsHiddenFrom(match, claims, client))
        {
            (view, births) = (ServiceRecordAccess.Without(view), ServiceRecordAccess.Without(births));
        }

        return new(view, viewAs, statuses) { CanChangeOptions = options.MayChange(claims.SeatOf(client), client.IsLocal), BattlePaused = claims.BattleWaitsForReturn(match.State.Battle), Reports = ReportsFor(viewAs), Births = births };
    }

    /// <summary>Lists each seat's last report for an observer of every side.</summary>
    /// <remarks>
    /// <para>Purpose: An observer of every side has no seat, so the view carries no last report.</para>
    /// <para>When to use: When an observer's update or the end of the match is made.</para>
    /// <para>Expected outcome: The reports in seat order when the observer sees every side, otherwise none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewAs">The seat watched as, or null for every side.</param>
    public ImmutableArray<TurnReport> ReportsFor(SeatId? viewAs) => viewAs is null ? [.. match.State.Seats.Select(seat => seat.LastTurn).OfType<TurnReport>()] : [];

    /// <summary>Builds the view that an observer looks at.</summary>
    /// <remarks>
    /// <para>Purpose: The view of every side, or the view of one seat.</para>
    /// <para>When to use: By the methods of this class, and by the session for a new observer.</para>
    /// <para>Expected outcome: A view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewAs">The seat watched as, or null for every side.</param>
    public MatchView ObserverView(SeatId? viewAs) => viewAs is { } seat ? match.ViewFor(seat) with { Diplomacy = SeatDiplomacy.None } : AllSidesView.For(match.Map, match.State);
}
