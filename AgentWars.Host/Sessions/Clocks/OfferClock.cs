using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>The clock that limits the answer to a battle offer.</summary>
/// <remarks>
/// <para>Purpose: With the turn timer on, a player cannot hold up the turn by leaving an offer unanswered. The clock starts when an offer reaches a seat and lasts a quarter of the turn time. At zero the offer counts as Ignore, through the same code as the player's own answer.</para>
/// <para>When to use: One for the session, called from the loop through <see cref="HostClocks"/>. Offers are asked one seat at a time, so each gets its own clock.</para>
/// <para>Expected outcome: Silent with the timer off, and for an offer to a seat that nobody holds, which the host already answers at once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class OfferClock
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

    /// <summary>The countdown of the offer.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the time to answer.</para>
    /// <para>When to use: Started when an offer reaches a seat.</para>
    /// <para>Expected outcome: Cleared when the offer is answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionClock _clock;

    /// <summary>Tells the seat about the offer clock.</summary>
    /// <remarks>
    /// <para>Purpose: Sends a message when the clock changes.</para>
    /// <para>When to use: At the end of each reconcile.</para>
    /// <para>Expected outcome: Silent with the timer off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ClockReport _report;

    /// <summary>The turn and the seat that the running clock is for.</summary>
    /// <remarks>
    /// <para>Purpose: A new question starts a new clock.</para>
    /// <para>When to use: Compared with the offer at each reconcile.</para>
    /// <para>Expected outcome: Null when no offer waits for a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (int Turn, SeatId Seat)? _key;

    /// <summary>Makes the offer clock.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the countdown.</para>
    /// <para>When to use: Once, by <see cref="HostClocks"/>.</para>
    /// <para>Expected outcome: A clock that does nothing until an offer reaches a seat with the timer on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The session's parts.</param>
    /// <param name="turn">The turn clock.</param>
    public OfferClock(ClockParts parts, TurnClock turn)
    {
        _parts = parts;
        _turn = turn;
        _clock = new SessionClock(ClockSlot.Offer, parts.Time, parts.Post);
        _report = new ClockReport(ClockKind.Offer, _clock);
    }

    /// <summary>The message that describes the clock now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client that attaches while the clock runs learn of it.</para>
    /// <para>When to use: When a client attaches or takes a seat.</para>
    /// <para>Expected outcome: Null when the clock is not active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClockUpdate? Current => _report.Current;

    /// <summary>The client that is asked, if any.</summary>
    /// <remarks>
    /// <para>Purpose: Only the seat that is asked sees this clock.</para>
    /// <para>When to use: When the clock is published or a client attaches.</para>
    /// <para>Expected outcome: The holder of the seat, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<ClientConnection> Audience() =>
        _key is { } key && _parts.Claims.Holders.FirstOrDefault(pair => pair.Key == key.Seat).Value is { } holder ? [holder] : [];

    /// <summary>Brings the clock in line with the offers.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a clock when an offer reaches a seat, and ends it when the offer is answered.</para>
    /// <para>When to use: At the top of each pass of the loop.</para>
    /// <para>Expected outcome: Nothing else changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reconcile()
    {
        if (_parts.Cycle.PauseHolds)
        {
            // The match waits for a player, so the offer's time stands still.
            _clock.Stop();
            _report.Publish(Audience);
            return;
        }

        _clock.Resume();
        var battles = _parts.Match.Battles;
        (int, SeatId)? key = null;
        if (_turn.Minutes is not null && battles.OffersOpen && battles.Asking is { } seat
            && _parts.Claims.Holders.FirstOrDefault(pair => pair.Key == seat).Value is { } holder && !_parts.Observers.Contains(holder))
        {
            key = (_parts.Match.State.TurnNumber, seat);
        }

        if (key != _key || (key is null && _clock.Active))
        {
            _clock.Clear();
            _key = key;
            if (key is not null && _turn.Minutes is { } minutes)
            {
                _clock.Start(ClockLengths.Quarter(minutes));
            }
        }

        _report.Publish(Audience);
    }

    /// <summary>Takes the end of the countdown.</summary>
    /// <remarks>
    /// <para>Purpose: The unanswered offer counts as Ignore.</para>
    /// <para>When to use: For a <see cref="ClockElapsed"/> of the offer slot.</para>
    /// <para>Expected outcome: True when the event was current and the offer was answered with Ignore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The event.</param>
    public bool Take(ClockElapsed elapsed)
    {
        if (!_clock.Take(elapsed) || _key is not { } key)
        {
            return false;
        }

        _ = _parts.Offers.Choose(key.Seat, new BattleChoiceRequest(key.Turn, null));
        _clock.Clear();
        _key = null;
        return true;
    }
}
