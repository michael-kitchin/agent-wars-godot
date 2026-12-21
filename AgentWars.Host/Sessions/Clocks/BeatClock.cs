using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>The clock that limits the ordering of one beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: With the turn timer on, a human party cannot hold up a battle. The clock starts when a beat opens for a human party that is connected, or when such a party returns during the beat, and it lasts a quarter of the turn time. At zero it works like the turn clock, with beat orders.</para>
/// <para>When to use: One for the session, called from the loop through <see cref="HostClocks"/>.</para>
/// <para>Expected outcome: A battle between AI sides, or with no connected human party, gets no clock. Only the seats that see the battle's hex are told, so no other seat can count beats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BeatClock
{
    /// <summary>What the clock reads and acts on.</summary>
    /// <remarks>
    /// <para>Purpose: The session's parts.</para>
    /// <para>When to use: By every member.</para>
    /// <para>Expected outcome: Set by the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ClockParts _parts;

    /// <summary>The turn clock, which holds the option.</summary>
    /// <remarks>
    /// <para>Purpose: A quarter of the turn time is this clock's length.</para>
    /// <para>When to use: When the clock starts.</para>
    /// <para>Expected outcome: The session's own turn clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TurnClock _turn;

    /// <summary>The countdown of the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the time to order a beat.</para>
    /// <para>When to use: Started when a human party is connected.</para>
    /// <para>Expected outcome: Cleared when the beat changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionClock _clock;

    /// <summary>The five seconds for draft orders.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the answers to <see cref="SendNow"/>.</para>
    /// <para>When to use: Opened at zero.</para>
    /// <para>Expected outcome: Closed once every asked party answered or the time ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly DraftWindow _drafts;

    /// <summary>Tells clients about the beat clock.</summary>
    /// <remarks>
    /// <para>Purpose: Sends a message when the clock changes.</para>
    /// <para>When to use: At the end of each reconcile.</para>
    /// <para>Expected outcome: Silent with the timer off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ClockReport _report;

    /// <summary>The battle and the beat that the flags belong to.</summary>
    /// <remarks>
    /// <para>Purpose: A new beat starts everything afresh.</para>
    /// <para>When to use: Compared with the battle at each reconcile.</para>
    /// <para>Expected outcome: Null when no battle runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (BattleId Battle, int Beat)? _key;

    /// <summary>Whether the clock has started for this beat.</summary>
    /// <remarks>
    /// <para>Purpose: It starts once for each beat.</para>
    /// <para>When to use: Set when it starts.</para>
    /// <para>Expected outcome: False until a human party is connected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _started;

    /// <summary>Whether the draft window of this beat has ended.</summary>
    /// <remarks>
    /// <para>Purpose: After that, a party that returns and is not ready commits no orders at once.</para>
    /// <para>When to use: Set when the window ends.</para>
    /// <para>Expected outcome: False until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _draftsDone;

    /// <summary>Makes the beat clock.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the countdowns of the clock.</para>
    /// <para>When to use: Once, by <see cref="HostClocks"/>.</para>
    /// <para>Expected outcome: A clock that does nothing until a beat opens with the timer on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The session's parts.</param>
    /// <param name="turn">The turn clock.</param>
    public BeatClock(ClockParts parts, TurnClock turn)
    {
        _parts = parts;
        _turn = turn;
        _clock = new SessionClock(ClockSlot.Beat, parts.Time, parts.Post);
        _drafts = new DraftWindow(new SessionClock(ClockSlot.BeatDrafts, parts.Time, parts.Post));
        _report = new ClockReport(ClockKind.Beat, _clock);
    }

    /// <summary>Whether time ran out for this beat.</summary>
    /// <remarks>
    /// <para>Purpose: From zero on, nobody can take the beat's Ready back.</para>
    /// <para>When to use: By the request handling.</para>
    /// <para>Expected outcome: False until the beat clock reached zero, and again for the next beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Zeroed { get; private set; }

    /// <summary>The message that describes the clock now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client that attaches while the clock runs learn of it.</para>
    /// <para>When to use: When a client attaches or takes a seat.</para>
    /// <para>Expected outcome: Null when the clock is not active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClockUpdate? Current => _report.Current;

    /// <summary>The clients that may see this clock.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that does not see the battle's hex gets no beat clock, because it would let that seat count beats.</para>
    /// <para>When to use: When the clock is published or a client attaches.</para>
    /// <para>Expected outcome: The holders of seats that see the battle's hex. Empty when no battle runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<ClientConnection> Audience() =>
        _parts.Match.State.Battle is { } battle
            ? _parts.Claims.Holders.Where(pair => BattleViews.Sees(_parts.Match.Map, _parts.Match.State, battle, pair.Key)).Select(pair => pair.Value)
            : [];

    /// <summary>Brings the clock in line with the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the clock for a new beat when a human party is connected, and lets a drop or a return count at once.</para>
    /// <para>When to use: At the top of each pass of the loop.</para>
    /// <para>Expected outcome: True when it committed a beat for a party, so that the caller sends views.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Reconcile()
    {
        bool changed = false;
        Battle? battle = _parts.Match.State.Battle;
        (BattleId, int)? key = battle is null ? null : (battle.Id, battle.Beat);
        if (key != _key)
        {
            _clock.Clear();
            _drafts.Close();
            _started = false;
            _draftsDone = false;
            Zeroed = false;
            _key = key;
        }

        if (battle is not null && (_parts.Cycle.PauseHolds || _parts.Cycle.WaitsForTurnPlans))
        {
            // The match waits for a player, or the beat for the AI sides' plans of the turn, so the beat's time stands still.
            _clock.Stop();
            _drafts.Stop();
        }
        else if (battle is not null && _turn.Minutes is { } minutes)
        {
            _clock.Resume();
            _drafts.Resume();
            List<(SeatId Seat, ClientConnection Client)> parties = Parties();
            if (!_started && parties.Count > 0)
            {
                _started = true;
                _clock.Start(ClockLengths.Quarter(minutes));
            }

            if (_drafts.IsOpen)
            {
                foreach (SeatId gone in _drafts.Pending.Where(seat => parties.All(row => row.Seat != seat)))
                {
                    _draftsDone |= _drafts.Answered(gone);
                }
            }

            if (Zeroed && _draftsDone)
            {
                foreach ((SeatId seat, _) in parties.Where(row => !_parts.Match.Battles.HasPlan(row.Seat)))
                {
                    _parts.Match.Battles.CommitBeat(seat, BeatOrders.None);
                    changed = true;
                }
            }
        }

        _report.Publish(Audience);
        return changed;
    }

    /// <summary>Takes the end of one of the countdowns of this clock.</summary>
    /// <remarks>
    /// <para>Purpose: Acts when the beat time or the wait for drafts ends.</para>
    /// <para>When to use: For a <see cref="ClockElapsed"/> of this clock's slots.</para>
    /// <para>Expected outcome: True when the event was current and a party was given its commitment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The event.</param>
    public bool Take(ClockElapsed elapsed)
    {
        switch (elapsed.Slot)
        {
            case ClockSlot.Beat when _clock.Take(elapsed) && _parts.Match.State.Battle is { } battle:
                Zeroed = true;
                List<SeatId> asked = [];
                foreach ((SeatId seat, ClientConnection client) in Parties().Where(row => !_parts.Match.Battles.HasPlan(row.Seat)))
                {
                    client.Send(new SendNow(ClockKind.Beat, battle.Beat));
                    asked.Add(seat);
                }

                _drafts.Open(asked);
                _draftsDone = !_drafts.IsOpen;
                return false;
            case ClockSlot.BeatDrafts when _drafts.Take(elapsed):
                foreach (SeatId seat in _drafts.Pending.Where(seat => !_parts.Match.Battles.HasPlan(seat)))
                {
                    // A Ready that crossed with the zero on its way here has already committed, and its orders stand.
                    _parts.Match.Battles.CommitBeat(seat, BeatOrders.None);
                }

                _drafts.Close();
                _draftsDone = true;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Takes the draft orders of a party that was asked for them.</summary>
    /// <remarks>
    /// <para>Purpose: Commits the orders of the draft for the beat, or none when they are not legal, without the player pressing Ready.</para>
    /// <para>When to use: For a <see cref="TimedBeatReadyRequest"/>.</para>
    /// <para>Expected outcome: Null when the party was asked for this beat. An <see cref="OrdersDropped"/> says why when the orders were not legal and none were committed. Otherwise a rejection that changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="client">The client that sent it.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? TimedReady(SeatId seat, ClientConnection client, TimedBeatReadyRequest request)
    {
        if (!Zeroed || _parts.Match.State.Battle is not { } battle || request.Beat != battle.Beat || !_drafts.Waits(seat))
        {
            return new RequestRejected(RejectionReason.StaleTurn, "No orders were asked for.");
        }

        RequestRejected? refusal = _parts.Offers.BeatReady(seat, new BeatReadyRequest(request.Beat, request.Orders ?? BeatOrders.None));
        if (refusal is not null)
        {
            _parts.Match.Battles.CommitBeat(seat, BeatOrders.None);
            client.Send(new OrdersDropped(ClockKind.Beat, [refusal.Detail]));
        }

        if (_drafts.Answered(seat))
        {
            _draftsDone = true;
        }

        return null;
    }

    /// <summary>The human parties of the battle whose players are connected.</summary>
    /// <remarks>
    /// <para>Purpose: The parties that the clock waits for and asks.</para>
    /// <para>When to use: By the clock.</para>
    /// <para>Expected outcome: A fresh list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private List<(SeatId Seat, ClientConnection Client)> Parties() =>
        [.. _parts.ConnectedHumans().Where(row => _parts.Match.Battles.Parties.Contains(row.Seat))];
}
