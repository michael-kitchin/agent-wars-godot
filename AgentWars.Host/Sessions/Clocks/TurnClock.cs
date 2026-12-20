using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>The clock that limits the planning of a turn.</summary>
/// <remarks>
/// <para>Purpose: With the turn timer on, no human can hold up the match. The clock is armed when the turn opens for planning and every human seat has been claimed. It starts when every connected human has watched the playback, or 60 seconds after it was armed. It stops while a battle holds the turn. At zero the host asks each seat that is not Ready for its draft orders and keeps the legal ones.</para>
/// <para>When to use: One for the session, called from the loop through <see cref="HostClocks"/>.</para>
/// <para>Expected outcome: With the timer off, nothing here acts and no clock message is sent. A change of the option takes effect when the next turn opens.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnClock
{
    /// <summary>What the clock reads and acts on.</summary>
    /// <remarks>
    /// <para>Purpose: The session's parts.</para>
    /// <para>When to use: By every member.</para>
    /// <para>Expected outcome: Set by the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ClockParts _parts;

    /// <summary>The countdown of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the planning time.</para>
    /// <para>When to use: Started when the playback is done.</para>
    /// <para>Expected outcome: Active from its start until the next turn opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionClock _clock;

    /// <summary>The wait for the playbacks.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the turn clock after at most 60 seconds, whether or not every player said that the playback ended.</para>
    /// <para>When to use: Started when the clock is armed.</para>
    /// <para>Expected outcome: Cleared when the turn clock starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionClock _wait;

    /// <summary>The five seconds for draft orders.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the answers to <see cref="SendNow"/>.</para>
    /// <para>When to use: Opened at zero.</para>
    /// <para>Expected outcome: Closed once every asked seat answered or the time ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly DraftWindow _drafts;

    /// <summary>Tells clients about the turn clock.</summary>
    /// <remarks>
    /// <para>Purpose: Sends a message when the clock changes.</para>
    /// <para>When to use: At the end of each reconcile.</para>
    /// <para>Expected outcome: Silent with the timer off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ClockReport _report;

    /// <summary>The highest turn for which each seat said that its playback ended.</summary>
    /// <remarks>
    /// <para>Purpose: The condition that starts the clock.</para>
    /// <para>When to use: Set by <see cref="PlaybackFinished"/>.</para>
    /// <para>Expected outcome: Only grows for a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, int> _played = [];

    /// <summary>The turn that the clock's flags belong to.</summary>
    /// <remarks>
    /// <para>Purpose: A new turn starts everything afresh.</para>
    /// <para>When to use: Compared with the match's turn number at each reconcile.</para>
    /// <para>Expected outcome: Zero before the first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _turn;

    /// <summary>The option as it was when the turn opened.</summary>
    /// <remarks>
    /// <para>Purpose: A change of the timer takes effect when the next turn opens.</para>
    /// <para>When to use: Read once for each turn.</para>
    /// <para>Expected outcome: Null for no timer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int? _minutes;

    /// <summary>Whether the clock is armed for this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Arming happens once, when every human seat was claimed.</para>
    /// <para>When to use: Set at the arming.</para>
    /// <para>Expected outcome: False until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _armed;

    /// <summary>Whether the turn clock itself has started.</summary>
    /// <remarks>
    /// <para>Purpose: It starts once for each turn.</para>
    /// <para>When to use: Set when it starts.</para>
    /// <para>Expected outcome: False until the playbacks are done or the wait ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _started;

    /// <summary>Whether the draft orders have all been taken or given up.</summary>
    /// <remarks>
    /// <para>Purpose: After that, any seat that is still not Ready commits nothing at once.</para>
    /// <para>When to use: Set when the draft window ends.</para>
    /// <para>Expected outcome: False until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _draftsDone;

    /// <summary>Makes the turn clock.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the countdowns of the clock.</para>
    /// <para>When to use: Once, by <see cref="HostClocks"/>.</para>
    /// <para>Expected outcome: A clock that does nothing until a turn opens with the timer on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The session's parts.</param>
    public TurnClock(ClockParts parts)
    {
        _parts = parts;
        _clock = new SessionClock(ClockSlot.Turn, parts.Time, parts.Post);
        _wait = new SessionClock(ClockSlot.PlaybackWait, parts.Time, parts.Post);
        _drafts = new DraftWindow(new SessionClock(ClockSlot.TurnDrafts, parts.Time, parts.Post));
        _report = new ClockReport(ClockKind.Turn, _clock);
        Window = _drafts;
    }

    /// <summary>The draft window, for tests that look at who was asked.</summary>
    /// <remarks>
    /// <para>Purpose: Exposes the window to the session's other clocks and tests.</para>
    /// <para>When to use: Read only.</para>
    /// <para>Expected outcome: The window of this clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DraftWindow Window { get; }

    /// <summary>The timer option of the turn that is open, in minutes, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The beat clock and the offer clock take a quarter of it.</para>
    /// <para>When to use: By the other clocks.</para>
    /// <para>Expected outcome: Null when the timer is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Minutes => _minutes;

    /// <summary>Whether time ran out for this turn.</summary>
    /// <remarks>
    /// <para>Purpose: From zero on, nobody can take Ready back or start a battle in this turn.</para>
    /// <para>When to use: By the request handling.</para>
    /// <para>Expected outcome: False until the turn clock reached zero, and again for the next turn.</para>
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

    /// <summary>Brings the clock in line with the match.</summary>
    /// <remarks>
    /// <para>Purpose: Arms, starts, stops and resumes the clock from what the match is doing now, and lets a drop or a removal count at once.</para>
    /// <para>When to use: At the top of each pass of the loop. It is cheap and does the same twice.</para>
    /// <para>Expected outcome: True when it committed something for a seat, so that the caller sends views.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Reconcile()
    {
        bool changed = false;
        int turn = _parts.Match.State.TurnNumber;
        if (turn != _turn)
        {
            Reset(turn);
        }

        if (_minutes is not null && !_parts.Match.IsEnded)
        {
            if (!_parts.Cycle.PlanningOpen)
            {
                _clock.Stop();
                _wait.Stop();
                _drafts.Stop();
            }
            else
            {
                _clock.Resume();
                _wait.Resume();
                _drafts.Resume();
                changed = Advance();
            }
        }

        _report.Publish(() => _parts.Claims.Holders.Select(pair => pair.Value));
        return changed;
    }

    /// <summary>Takes the end of one of the countdowns of this clock.</summary>
    /// <remarks>
    /// <para>Purpose: Acts when the planning time, the wait for the playbacks or the wait for drafts ends.</para>
    /// <para>When to use: For a <see cref="ClockElapsed"/> of this clock's slots.</para>
    /// <para>Expected outcome: True when the event was current and something changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The event.</param>
    public bool Take(ClockElapsed elapsed)
    {
        switch (elapsed.Slot)
        {
            case ClockSlot.PlaybackWait when _wait.Take(elapsed):
                Begin();
                return false;
            case ClockSlot.Turn when _clock.Take(elapsed):
                Zero();
                return false;
            case ClockSlot.TurnDrafts when _drafts.Take(elapsed):
                foreach (SeatId seat in _drafts.Pending.Where(seat => !_parts.Cycle.Commitments.HasCommitted(seat)))
                {
                    _parts.Cycle.Commitments.Commit(seat, OrderSet.Empty);
                }

                _drafts.Close();
                _draftsDone = true;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Notes that a player's playback of the last turn ended.</summary>
    /// <remarks>
    /// <para>Purpose: The turn clock starts when every connected human has said so.</para>
    /// <para>When to use: For a <see cref="PlaybackFinishedRequest"/> from a seat.</para>
    /// <para>Expected outcome: The highest turn for the seat is kept. A number from the future is ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that sent it.</param>
    /// <param name="turn">The turn that it names.</param>
    public void PlaybackFinished(SeatId seat, int turn)
    {
        if (turn <= _parts.Match.State.TurnNumber && turn > _played.GetValueOrDefault(seat))
        {
            _played[seat] = turn;
        }
    }

    /// <summary>Takes the draft orders of a seat that was asked for them.</summary>
    /// <remarks>
    /// <para>Purpose: Commits the legal orders of the draft and drops the others, without the player pressing Ready.</para>
    /// <para>When to use: For a <see cref="TimedReadyRequest"/>.</para>
    /// <para>Expected outcome: Null when the seat was asked for this turn, with its orders committed and an <see cref="OrdersDropped"/> sent for what was dropped. Otherwise a rejection that changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="client">The client that sent it.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? TimedReady(SeatId seat, ClientConnection client, TimedReadyRequest request)
    {
        if (!Zeroed || request.TurnNumber != _turn || !_drafts.Waits(seat))
        {
            return new RequestRejected(RejectionReason.StaleTurn, "No orders were asked for.");
        }

        OrderSet draft = (request.Orders ?? OrderSet.Empty).Normalized();
        KeptOrders kept = OrderRules.KeepLegal(_parts.Match.Map, _parts.Match.State, seat, draft);
        _parts.Cycle.Commitments.Commit(seat, kept.Orders);
        if (!kept.Problems.IsDefaultOrEmpty)
        {
            client.Send(new OrdersDropped(ClockKind.Turn, kept.Problems));
        }

        if (_drafts.Answered(seat))
        {
            _draftsDone = true;
        }

        return null;
    }

    /// <summary>Starts a new turn's state.</summary>
    /// <remarks>
    /// <para>Purpose: Forgets what belonged to the last turn and reads the option, which takes effect now.</para>
    /// <para>When to use: When the match's turn number changes.</para>
    /// <para>Expected outcome: Every countdown cleared and every flag false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The new turn number.</param>
    private void Reset(int turn)
    {
        _clock.Clear();
        _wait.Clear();
        _drafts.Close();
        _armed = false;
        _started = false;
        _draftsDone = false;
        Zeroed = false;
        _turn = turn;
        _minutes = _parts.Match.State.Settings.Humans.TurnTimerMinutes;
    }

    /// <summary>Arms and starts the clock when its conditions hold, and finishes what time's end left open.</summary>
    /// <remarks>
    /// <para>Purpose: The state machine of the turn clock between a turn's opening and its zero.</para>
    /// <para>When to use: From <see cref="Reconcile"/> while planning is open.</para>
    /// <para>Expected outcome: True when a seat was given its commitment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool Advance()
    {
        bool changed = false;
        if (!_armed)
        {
            if (!_parts.Claims.EveryHumanSeatWasClaimed || !_parts.Match.State.Seats.Any(row => row.Kind == SeatKind.Human && row.IsActive))
            {
                return false;
            }

            _armed = true;
            _wait.Start(ClockLengths.PlaybackWait);
        }

        if (!_started && PlaybackDone())
        {
            Begin();
        }

        if (_drafts.IsOpen)
        {
            foreach (SeatId gone in _drafts.Pending.Where(seat => !_parts.ConnectedHumans().Any(row => row.Seat == seat)))
            {
                _draftsDone |= _drafts.Answered(gone);
            }
        }

        if (Zeroed && _draftsDone)
        {
            // A player who comes back after time ran out holds nobody up: the seat plays its standing orders.
            foreach ((SeatId seat, _) in _parts.ConnectedHumans().Where(row => !_parts.Cycle.Commitments.HasCommitted(row.Seat)))
            {
                _parts.Cycle.Commitments.Commit(seat, OrderSet.Empty);
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>Starts the turn clock itself.</summary>
    /// <remarks>
    /// <para>Purpose: The playbacks are done, or the wait for them ran out.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: The planning time runs, and the wait for playbacks is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Begin()
    {
        if (_started || _minutes is not { } minutes)
        {
            return;
        }

        _started = true;
        _wait.Clear();
        _clock.Start(ClockLengths.Turn(minutes));
    }

    /// <summary>Whether every connected human has said that the playback ended.</summary>
    /// <remarks>
    /// <para>Purpose: The condition that starts the clock before the 60 seconds. With nobody connected, the wait is over at once.</para>
    /// <para>When to use: While armed and not started.</para>
    /// <para>Expected outcome: True when no connected human is still watching.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool PlaybackDone() => _parts.ConnectedHumans().All(row => _played.GetValueOrDefault(row.Seat) >= _turn);

    /// <summary>Handles zero: asks every seat that is not Ready for its draft orders.</summary>
    /// <remarks>
    /// <para>Purpose: Draft orders live on the players' computers.</para>
    /// <para>When to use: When the planning time ends.</para>
    /// <para>Expected outcome: A <see cref="SendNow"/> to each seat that is not Ready, and a five-second window. With none to ask, the turn goes on at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Zero()
    {
        Zeroed = true;
        List<SeatId> asked = [];
        foreach ((SeatId seat, ClientConnection client) in _parts.ConnectedHumans().Where(row => !_parts.Cycle.Commitments.HasCommitted(row.Seat)))
        {
            client.Send(new SendNow(ClockKind.Turn, _turn));
            asked.Add(seat);
        }

        _drafts.Open(asked);
        _draftsDone = !_drafts.IsOpen;
    }
}
