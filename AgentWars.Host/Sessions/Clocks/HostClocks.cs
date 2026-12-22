using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>The turn clock, the beat clock and the offer clock of one session.</summary>
/// <remarks>
/// <para>Purpose: With the turn timer on, no human can hold up the match. This class is the one place that the loop and the request handling talk to, and it hands each call to the clock that owns it.</para>
/// <para>When to use: One for each session. <see cref="Reconcile"/> runs at the top of each pass of the loop, <see cref="Take"/> for each <see cref="ClockElapsed"/>, and <see cref="Handle"/> for the three requests that belong to the clocks.</para>
/// <para>Expected outcome: With the timer off, nothing here sends a message or changes the match. Everything runs inside the session's event loop, and only the countdowns wait outside it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HostClocks
{
    /// <summary>What the clocks read and act on.</summary>
    /// <remarks>
    /// <para>Purpose: The session's parts.</para>
    /// <para>When to use: By every member.</para>
    /// <para>Expected outcome: Set by the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ClockParts _parts;

    /// <summary>The turn clock.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the planning of a turn.</para>
    /// <para>When to use: By the members below.</para>
    /// <para>Expected outcome: Made with the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TurnClock _turn;

    /// <summary>The beat clock.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the ordering of a beat.</para>
    /// <para>When to use: By the members below.</para>
    /// <para>Expected outcome: Made with the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly BeatClock _beat;

    /// <summary>The offer clock.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the answer to a battle offer.</para>
    /// <para>When to use: By the members below.</para>
    /// <para>Expected outcome: Made with the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly OfferClock _offer;

    /// <summary>Makes the clocks of a session.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the three clocks over the session's parts.</para>
    /// <para>When to use: Once, when the session is made.</para>
    /// <para>Expected outcome: Clocks that do nothing until a turn opens with the timer on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The session's parts.</param>
    public HostClocks(ClockParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        _parts = parts;
        _turn = new TurnClock(parts);
        _beat = new BeatClock(parts, _turn);
        _offer = new OfferClock(parts, _turn);
    }

    /// <summary>Whether time ran out for this turn, so that nobody can take Ready back or start a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the request handling refuse an unready or a start of a battle after zero.</para>
    /// <para>When to use: For an unready request and a start-battle request.</para>
    /// <para>Expected outcome: False with the timer off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TurnTimeIsUp => _turn.Zeroed;

    /// <summary>Whether time ran out for this beat, so that nobody can take the beat's Ready back.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the request handling refuse a beat's unready after zero.</para>
    /// <para>When to use: For a beat-unready request.</para>
    /// <para>Expected outcome: False with the timer off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BeatTimeIsUp => _beat.Zeroed;

    /// <summary>The draft window of the turn, for tests.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see which seats were asked.</para>
    /// <para>When to use: In tests only.</para>
    /// <para>Expected outcome: The turn clock's window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal DraftWindow TurnDrafts => _turn.Window;

    /// <summary>Brings every clock in line with the match.</summary>
    /// <remarks>
    /// <para>Purpose: Arms, starts, stops and resumes the clocks from what the match is doing, so a drop, a removal, a battle and the next turn all count without an event of their own.</para>
    /// <para>When to use: At the top of each pass of the loop.</para>
    /// <para>Expected outcome: Views are sent when a clock committed something for a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reconcile()
    {
        bool changed = _turn.Reconcile();
        changed |= _beat.Reconcile();
        _offer.Reconcile();
        if (changed)
        {
            _parts.Cycle.SendViews();
        }
    }

    /// <summary>Takes the end of a countdown.</summary>
    /// <remarks>
    /// <para>Purpose: Acts on a clock that ran out. An event that is no longer current changes nothing.</para>
    /// <para>When to use: For each <see cref="ClockElapsed"/> that the loop reads.</para>
    /// <para>Expected outcome: Views are sent when the end changed what the seats were committed to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The event.</param>
    public void Take(ClockElapsed elapsed)
    {
        ArgumentNullException.ThrowIfNull(elapsed);
        bool changed = elapsed.Slot switch
        {
            ClockSlot.Turn or ClockSlot.PlaybackWait or ClockSlot.TurnDrafts => _turn.Take(elapsed),
            ClockSlot.Beat or ClockSlot.BeatDrafts => _beat.Take(elapsed),
            ClockSlot.Offer => _offer.Take(elapsed),
            _ => false,
        };
        if (changed)
        {
            _parts.Cycle.SendViews();
        }
    }

    /// <summary>Handles a request that belongs to the clocks.</summary>
    /// <remarks>
    /// <para>Purpose: A playback that ended, and draft orders that the host asked for. None of them is answered with a new view unless it committed something.</para>
    /// <para>When to use: For a <see cref="PlaybackFinishedRequest"/>, a <see cref="TimedReadyRequest"/> or a <see cref="TimedBeatReadyRequest"/> from a client.</para>
    /// <para>Expected outcome: A client without a seat, or one that only watches, is told that it has no seat. A request that was not asked for is rejected as stale.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that sent it.</param>
    /// <param name="request">The request.</param>
    public void Handle(ClientConnection client, ClientMessage request)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);
        if (_parts.Claims.SeatOf(client) is not { } seat || _parts.Observers.Contains(client))
        {
            if (request is not PlaybackFinishedRequest)
            {
                client.Send(new RequestRejected(RejectionReason.NoSeat, "Claim a seat first."));
            }

            return;
        }

        RequestRejected? rejection = null;
        switch (request)
        {
            case PlaybackFinishedRequest played:
                _turn.PlaybackFinished(seat, played.TurnNumber);
                return;
            case TimedReadyRequest timed:
                rejection = _turn.TimedReady(seat, client, timed);
                break;
            case TimedBeatReadyRequest beat:
                rejection = _beat.TimedReady(seat, client, beat);
                break;
        }

        if (rejection is not null)
        {
            client.Send(rejection);
            return;
        }

        _parts.Cycle.SendViews();
    }

    /// <summary>Tells a client about the clocks that run and that it may see.</summary>
    /// <remarks>
    /// <para>Purpose: A client that attaches or takes a seat while a clock runs must learn of it, because no message follows until the clock changes.</para>
    /// <para>When to use: When a client attaches, and after a request to claim a seat.</para>
    /// <para>Expected outcome: One message for each active clock that the client may see. Nothing with the timer off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public void SendCurrent(ClientConnection client)
    {
        ArgumentNullException.ThrowIfNull(client);
        if (_parts.Claims.SeatOf(client) is null)
        {
            return;
        }

        if (_turn.Current is { } turn)
        {
            client.Send(turn);
        }

        if (_beat.Current is { } beat && _beat.Audience().Contains(client))
        {
            client.Send(beat);
        }

        if (_offer.Current is { } offer && _offer.Audience().Contains(client))
        {
            client.Send(offer);
        }
    }

    /// <summary>Makes the refusal for a request that comes after time ran out.</summary>
    /// <remarks>
    /// <para>Purpose: The refusal that says time is up has one sentence.</para>
    /// <para>When to use: By the request handling.</para>
    /// <para>Expected outcome: A rejection with <see cref="RejectionReason.TimeIsUp"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RequestRejected TimeIsUpRefusal() => new(RejectionReason.TimeIsUp, "The time is up.");
}
