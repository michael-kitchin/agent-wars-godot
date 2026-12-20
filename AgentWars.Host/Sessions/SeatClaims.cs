using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Which client holds which seat, and which seats have ever been claimed.</summary>
/// <remarks>
/// <para>Purpose: Applies the claim rules in one place. A human seat can be claimed, dropped and reclaimed. An AI seat can never be claimed.</para>
/// <para>When to use: Only the session's loop touches it.</para>
/// <para>Expected outcome: At most one holder for each seat, and at most one seat for each client.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="seating">The seats of the match.</param>
/// <param name="isActive">Tells whether a seat is still in the match, or null when every seat is.</param>
/// <param name="players">The register of the players who signed in, or null when nobody does. A seat that a player took is kept for that player until the host opens it.</param>
internal sealed class SeatClaims(SessionSeats seating, Func<SeatId, bool>? isActive = null, PlayerRegister? players = null)
{
    /// <summary>The register of the players who signed in.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the requests that release and remove players reach the seats that the register keeps.</para>
    /// <para>When to use: By the session's seat rules.</para>
    /// <para>Expected outcome: Null when no player signs in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayerRegister? Players => players;

    /// <summary>The seats as they are now.</summary>
    /// <remarks>
    /// <para>Purpose: A handover changes a seat's kind, so the claims read the list each time.</para>
    /// <para>When to use: By every member of this class.</para>
    /// <para>Expected outcome: The session's current list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatList Roster => seating.Current;

    /// <summary>The client that holds each claimed seat.</summary>
    /// <remarks>
    /// <para>Purpose: Is the only record of which connection speaks for which seat.</para>
    /// <para>When to use: Changed only by <see cref="TryClaim"/> and <see cref="Release"/>.</para>
    /// <para>Expected outcome: At most one client for each seat, and no AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, ClientConnection> _holders = [];

    /// <summary>The seats that were claimed at least once.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a seat that nobody has joined yet from one whose client dropped. Only the first kind holds up the first turn.</para>
    /// <para>When to use: Read by <see cref="EveryHumanSeatWasClaimed"/>.</para>
    /// <para>Expected outcome: Grows with each first claim and never shrinks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<SeatId> _everClaimed = [];

    /// <summary>Whether every human seat has been claimed at least once.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the first turn until every human has joined. A human seat that is knocked out does not count, so that a loaded match is not held for a player who is not coming back.</para>
    /// <para>When to use: Read before each resolution.</para>
    /// <para>Expected outcome: True when no active human seat is still waiting for its first client. Nothing differs in a new match, where no seat is out before the first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool EveryHumanSeatWasClaimed => seating.Humans.Where(seat => isActive?.Invoke(seat.Id) ?? true).All(seat => _everClaimed.Contains(seat.Id));

    /// <summary>Whether any seat has been claimed since the session began.</summary>
    /// <remarks>
    /// <para>Purpose: A match whose first player has not come yet is not paused for want of players, so a pause needs a connection that once existed.</para>
    /// <para>When to use: By the pause rule for a match with nobody connected.</para>
    /// <para>Expected outcome: True once any client held any seat, even if it left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnyClaimed => _everClaimed.Count > 0;

    /// <summary>Tells whether a seat has been claimed since the session began.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that someone claimed cannot be handed to an AI commander.</para>
    /// <para>When to use: By the handover check.</para>
    /// <para>Expected outcome: True once any client held the seat, even if it left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool WasClaimed(SeatId seat) => _everClaimed.Contains(seat);

    /// <summary>The current seat holders.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs each claimed seat with the client that gets its view.</para>
    /// <para>When to use: When sending views or the end of the match. Do not change claims while looping over it.</para>
    /// <para>Expected outcome: A live, read-only look at the current holders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyCollection<KeyValuePair<SeatId, ClientConnection>> Holders => _holders;

    /// <summary>Tries to give a client a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Checks, in order: the client holds no seat, the seat exists, the seat is human, nobody holds it, and no other player keeps it. A player who signed in then keeps the seat and gets a token for it.</para>
    /// <para>When to use: On a claim request.</para>
    /// <para>Expected outcome: Null when the claim succeeded, or the reason it was refused. A player who signed in is sent a <see cref="SeatToken"/> when the seat is new to them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client making the claim.</param>
    /// <param name="seat">The seat it asks for.</param>
    public RejectionReason? TryClaim(ClientConnection client, SeatId seat)
    {
        GameLog.Debug("Claim of {0}", seat);
        if (SeatOf(client) is not null)
        {
            return RejectionReason.AlreadySeated;
        }

        switch (Roster.Find(seat))
        {
            case null:
                return RejectionReason.UnknownSeat;
            case { } row when !seating.CountsAsHuman(row):
                return RejectionReason.SeatNotHuman;
        }

        if (_holders.ContainsKey(seat))
        {
            return RejectionReason.SeatTaken;
        }

        byte[]? token = null;
        if (players is not null && client.PlayerId is { } player && !players.TryTakeSeat(player, seat, out token))
        {
            return RejectionReason.SeatKept;
        }

        _holders[seat] = client;
        _everClaimed.Add(seat);
        if (token is not null)
        {
            client.Send(new SeatToken(seat, token));
        }

        return null;
    }

    /// <summary>Counts a seat as claimed although nobody holds it.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that nobody took when a hosted match began follows its standing orders, and the first turn must not wait for a player who is not coming.</para>
    /// <para>When to use: At the start of a hosted match, for each empty human seat.</para>
    /// <para>Expected outcome: <see cref="EveryHumanSeatWasClaimed"/> no longer waits for the seat. Anyone may still claim it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void MarkClaimed(SeatId seat) => _everClaimed.Add(seat);

    /// <summary>Tells whether a seat of a person has nobody and is kept for nobody.</summary>
    /// <remarks>
    /// <para>Purpose: A new player who signs in when no such seat is open is refused, because they could only wait. A seat that is knocked out counts as open, because its player can still watch the match, as the friend of a loaded match whose own side was out.</para>
    /// <para>When to use: On the loop, by the session, after each event.</para>
    /// <para>Expected outcome: True when some human seat, active or out, has no holder and no player who keeps it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="register">The players of the run.</param>
    public bool AnyOpen(PlayerRegister register)
    {
        ArgumentNullException.ThrowIfNull(register);
        return seating.Humans.Any(seat => !_holders.ContainsKey(seat.Id) && register.HolderOf(seat.Id) is null);
    }

    /// <summary>Gives a returning player's new connection the seat that is kept for them.</summary>
    /// <remarks>
    /// <para>Purpose: A player who rejoins with a token holds their seat again without asking, in the same step in which their old connection stops holding it, so the seat is never vacant in between.</para>
    /// <para>When to use: When a signed-in connection attaches.</para>
    /// <para>Expected outcome: The seat and the connection that held it, or null when the connection is not a player's or the player keeps no seat. A seat that is no longer human is let go.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fresh">The new connection.</param>
    public ReturnedSeat? Return(ClientConnection fresh)
    {
        ArgumentNullException.ThrowIfNull(fresh);
        if (players is null || fresh.PlayerId is not { } player || players.SeatOf(player) is not { } seat)
        {
            return null;
        }

        if (Roster.Find(seat) is not { } row || !seating.CountsAsHuman(row))
        {
            players.EndToken(player);
            return null;
        }

        _holders.TryGetValue(seat, out ClientConnection? previous);
        _holders[seat] = fresh;
        _everClaimed.Add(seat);
        return new ReturnedSeat(seat, previous);
    }

    /// <summary>Takes a seat away from its holder.</summary>
    /// <remarks>
    /// <para>Purpose: A released or removed seat is vacant until somebody claims it, and follows its standing orders meanwhile.</para>
    /// <para>When to use: When the host releases a seat or removes its player.</para>
    /// <para>Expected outcome: The connection that held it, or null when none did.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public ClientConnection? Vacate(SeatId seat)
    {
        if (!_holders.Remove(seat, out ClientConnection? holder))
        {
            return null;
        }

        return holder;
    }

    /// <summary>Frees the seat a client holds, if any.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the seat vacant when its client drops.</para>
    /// <para>When to use: When a client's connection ends.</para>
    /// <para>Expected outcome: The seat that became vacant, or null when the client held none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that left.</param>
    public SeatId? Release(ClientConnection client)
    {
        GameLog.Debug("Releasing the seat of a client");
        SeatId? seat = SeatOf(client);
        if (seat is { } held)
        {
            _holders.Remove(held);
        }

        return seat;
    }

    /// <summary>Finds the seat a client holds.</summary>
    /// <remarks>
    /// <para>Purpose: The host decides which seat a request is for from the connection, never from the request.</para>
    /// <para>When to use: On every request after a claim.</para>
    /// <para>Expected outcome: The seat, or null when the client holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client to look up.</param>
    public SeatId? SeatOf(ClientConnection client)
    {
        GameLog.Trace("Looking up the seat of a client");
        foreach ((SeatId seat, ClientConnection holder) in _holders)
        {
            if (ReferenceEquals(holder, client))
            {
                return seat;
            }
        }

        return null;
    }

    /// <summary>Tells whether a seat is a human seat with no client.</summary>
    /// <remarks>
    /// <para>Purpose: A vacant seat does not hold up a turn. An AI seat is never vacant.</para>
    /// <para>When to use: When deciding whether the turn can resolve and what to show as a seat's phase.</para>
    /// <para>Expected outcome: True for a human seat nobody holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat to check.</param>
    public bool IsVacant(Seat seat)
    {
        GameLog.Trace("Checking whether {0} is vacant", seat.Id);
        return seat.Kind == SeatKind.Human && !_holders.ContainsKey(seat.Id);
    }

    /// <summary>Tells whether the player of a seat is away, also when the stand-in commander plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The pause asks whose seat it is: a seat that the stand-in plays has no client and still belongs to a person. <see cref="IsVacant"/> stays false for it, so that the turn waits for the stand-in's plan.</para>
    /// <para>When to use: By the pause.</para>
    /// <para>Expected outcome: True for a human seat or a stand-in seat that no client holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsAway(Seat seat)
    {
        GameLog.Trace("Checking whether the player of {0} is away", seat.Id);
        return seating.CountsAsHuman(seat) && !_holders.ContainsKey(seat.Id);
    }

    /// <summary>Tells whether a battle waits for one of its human parties to come back.</summary>
    /// <remarks>
    /// <para>Purpose: A battle with a human party pauses while every human party's seat is vacant, so that a player who dropped can reclaim the seat and carry on. A vacant party beside a seated human party misses its beats instead.</para>
    /// <para>When to use: Before a beat is played, and when a view is sent.</para>
    /// <para>Expected outcome: True when the battle has at least one human party and none of them is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle in progress, or null.</param>
    public bool BattleWaitsForReturn(Battle? battle)
    {
        GameLog.Trace("Checking whether battle {0} waits for a human party", battle?.Id);
        if (battle is null)
        {
            return false;
        }

        Seat[] humans = [.. Roster.Seats.Where(seat => seat.Kind == SeatKind.Human && battle.IsParty(Owner.Of(seat.Id)))];
        return humans.Length > 0 && humans.All(IsVacant);
    }

    /// <summary>Lists the public status of every seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells every client who is vacant, planning, Ready, in the battle or waiting for it. A seat's kind comes from the seat list and never from the state.</para>
    /// <para>When to use: When a view is sent.</para>
    /// <para>Expected outcome: One status for each seat, in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="commitments">The orders committed this turn.</param>
    /// <param name="battle">The battle in progress, or null. Its party seats are in battle and every other seat that is not vacant waits for it.</param>
    public ImmutableArray<SeatStatus> Statuses(TurnCommitments commitments, Battle? battle = null)
    {
        GameLog.Trace("Listing the status of every seat");
        return [.. Roster.Seats.Select(seat => new SeatStatus(seat.Id, seating.CountsAsHuman(seat) ? SeatKind.Human : SeatKind.Ai, seat.Nickname, PhaseOf(seat, commitments, battle)) { IsStandIn = seating.IsStandIn(seat.Id) })];
    }

    /// <summary>Finds the public phase of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: A battle comes before the orders of the turn, and a vacant seat before both.</para>
    /// <para>When to use: By <see cref="Statuses"/>.</para>
    /// <para>Expected outcome: The phase that every client sees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatPhase PhaseOf(Seat seat, TurnCommitments commitments, Battle? battle) =>
        IsVacant(seat) ? SeatPhase.Vacant
        : battle is not null ? (battle.IsParty(Owner.Of(seat.Id)) ? SeatPhase.InBattle : SeatPhase.Waiting)
        : commitments.HasCommitted(seat.Id) ? SeatPhase.Ready : SeatPhase.Planning;
}
