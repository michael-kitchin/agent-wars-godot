using AgentWars.Core.Logging;
using AgentWars.Core.Edits;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.Clocks;

namespace AgentWars.Host.Sessions;

/// <summary>Decides what each request from a client does.</summary>
/// <remarks>
/// <para>Purpose: Decides the seat from the connection, then sends the request to the code that applies it, and answers the sender and the other clients. It holds no state of its own.</para>
/// <para>When to use: By <see cref="HostSession"/>, on its one thread, for each request the loop reads.</para>
/// <para>Expected outcome: An accepted request sends new views to every seated client, except an edit or a batch of edits that only its own seat hears about. A rejection goes back only to the sender.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">The parts of the session that the requests work with.</param>
internal sealed class SessionRequests(SessionRequestsParts parts)
{
    /// <summary>Answers requests to hand a seat to an AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the checks and the changes of a handover.</para>
    /// <para>When to use: Set by the session when it builds the handler.</para>
    /// <para>Expected outcome: Never null once the session is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatHandovers Handovers { get; init; }

    /// <summary>Says who has control of the host.</summary>
    /// <remarks>
    /// <para>Purpose: The hand-over of a seat is for whoever has control.</para>
    /// <para>When to use: Set when the session is made.</para>
    /// <para>Expected outcome: The same control as the options use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HostControl Control { get; init; }

    /// <summary>Opens the seats of players who are away, and removes players.</summary>
    /// <remarks>
    /// <para>Purpose: Handles the two requests that take a seat away from its player.</para>
    /// <para>When to use: Set when the session is made.</para>
    /// <para>Expected outcome: One for the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlayerRequests Players { get; init; }

    /// <summary>The clocks of the session.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the requests that belong to the clocks and says when time is up, so that an unready or a start of a battle can be refused.</para>
    /// <para>When to use: Set when the session is made.</para>
    /// <para>Expected outcome: The session's own clocks, which the loop also reconciles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HostClocks Clocks { get; init; }

    /// <summary>The pause that answers for dropped players.</summary>
    /// <remarks>
    /// <para>Purpose: Takes <see cref="AnswerDropRequest"/> and <see cref="WaitForPlayerRequest"/>.</para>
    /// <para>When to use: By <see cref="Handle"/>.</para>
    /// <para>Expected outcome: The session's pause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Pausing.MatchPause Pause { get; init; }

    /// <summary>The seats that the stand-in commander plays, which a claim takes back.</summary>
    /// <remarks>
    /// <para>Purpose: A player who claims the seat of a stand-in gets it back at once.</para>
    /// <para>When to use: By the claim request.</para>
    /// <para>Expected outcome: The session's stand-in seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StandIns.StandInSeats StandIns { get; init; }

    /// <summary>The replay requests, which are read from the match file and cut to the client's seat.</summary>
    /// <remarks>
    /// <para>Purpose: Takes <see cref="ReplayTurnsRequest"/> and <see cref="ReplayStepRequest"/>, and the session loop hands it each answer.</para>
    /// <para>When to use: By <see cref="Handle"/>, and by the session for a posted answer.</para>
    /// <para>Expected outcome: The session's replay requests.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ReplayRequests Replays { get; init; }

    /// <summary>The match.</summary>
    private readonly HostedMatch _match = parts.Match;

    /// <summary>The seat claims.</summary>
    private readonly SeatClaims _claims = parts.Claims;

    /// <summary>The observers.</summary>
    private readonly Observers _observers = parts.Observers;

    /// <summary>Builds the views the answers carry.</summary>
    private readonly SessionBroadcast _broadcast = parts.Broadcast;

    /// <summary>Changes the match's options.</summary>
    private readonly OptionRequests _options = parts.Options;

    /// <summary>Applies the orders of a seat.</summary>
    private readonly SeatRequests _seats = parts.Seats;

    /// <summary>Holds the turn's commitments and sends the views.</summary>
    private readonly TurnCycle _cycle = parts.Cycle;

    /// <summary>Answers observer requests.</summary>
    private readonly ObserverRequests _observerRequests = new(parts.Match, parts.Observers, parts.Broadcast);

    /// <summary>Answers requests to change the rules.</summary>
    private readonly RuleRequests _ruleRequests = new(parts.Match, parts.Options, parts.Cycle.Keeper);

    /// <summary>Answers requests to stage and cancel messages.</summary>
    private readonly MessageRequests _messageRequests = new(parts.Match, parts.Cycle.Keeper);

    /// <summary>Handles one request from a client.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the seat from the connection, then claims, edits, commits or withdraws.</para>
    /// <para>When to use: For each request the loop reads.</para>
    /// <para>Expected outcome: An accepted request sends new views to every seated client, except an edit or a batch of edits that only its own seat hears about. A rejection goes back only to the sender. It changes nothing, except that a queue edit or a batch may apply in part: its seat then gets the rejection and after it a new view.</para>
    /// </remarks>
    /// <param name="client">The connection that sent the request.</param>
    /// <param name="request">The request.</param>
    /// <exception cref="InvalidOperationException">The type is one the loop does not know, which means a type was added without a case here.</exception>
    public void Handle(ClientConnection client, ClientMessage request)
    {
        if (request is PlaybackFinishedRequest or TimedReadyRequest or TimedBeatReadyRequest)
        {
            Clocks.Handle(client, request);
            return;
        }

        if (request is ReplayTimelineRequest or ReplayTurnsRequest or ReplayStepRequest or ReplayBeatsRequest or ReplayBeatRequest)
        {
            Replays.Handle(client, request);
            return;
        }

        if (request is AnswerDropRequest or WaitForPlayerRequest)
        {
            if (Pause.Handle(client, request) is { } refused)
            {
                client.Send(refused);
            }

            return;
        }

        MatchState before = _match.State;
        TurnCommitments commitments = _cycle.Commitments;
        RequestRejected? rejection = (request, _claims.SeatOf(client)) switch
        {
            (ObserveRequest observe, var seated) => _observerRequests.Observe(client, observe, _cycle.AnyHumanPlays(), _claims.Statuses(commitments, _match.State.Battle), seated),
            (EditRequest or EditBatchRequest, _) when _observers.Contains(client) => new RequestRejected(RejectionReason.ObserveRefused, "An observer gives no orders."),
            (StageMessageRequest or CancelMessageRequest, _) when _observers.Contains(client) && !IsPlayerWatching(client) => new RequestRejected(RejectionReason.ObserveRefused, "An observer writes no messages."),
            (ReadyRequest ready, _) when _observers.Contains(client) => _observerRequests.Ask(client, ready.TurnNumber, true),
            (UnreadyRequest unready, _) when _observers.Contains(client) => _observerRequests.Ask(client, unready.TurnNumber, false),
            (StartBattleRequest, _) when _observers.Contains(client) => new RequestRejected(RejectionReason.ObserveRefused, "An observer starts no battle."),
            (BattleChoiceRequest choice, _) when _observers.Contains(client) => _cycle.Offers.ChooseAsObserver(client.IsLocal, choice),
            (BeatReadyRequest or BeatUnreadyRequest or ExitBattleRequest or BattleCargoSlotRequest, _) when _observers.Contains(client) => _cycle.Offers.AsObserver(client.IsLocal, request),
            (ChangeOptionsRequest change, var held) => _options.Change(held, IsLocalObserver(client), change),
            (HandSeatToAiRequest hand, var held) => Handovers.Handle(Control.Controls(client, held, IsLocalObserver(client)), hand, _cycle.SeatHandedToAi),
            (LobbyRequest, _) => new RequestRejected(RejectionReason.NotInLobby, "There is no lobby now."),
            (ReleaseSeatRequest release, var held) => Players.Release(client, held, release),
            (RemovePlayerRequest remove, var held) => Players.Remove(client, held, remove),
            (ChangeRulesRequest rules, var held) => _ruleRequests.Change(held, IsLocalObserver(client), rules),
            (ClaimSeatRequest claim, _) => Claim(client, claim),
            (_, null) => new RequestRejected(RejectionReason.NoSeat, "Claim a seat first."),
            (UnreadyRequest or StartBattleRequest, _) when Clocks.TurnTimeIsUp => HostClocks.TimeIsUpRefusal(),
            (BeatUnreadyRequest, _) when Clocks.BeatTimeIsUp => HostClocks.TimeIsUpRefusal(),
            (BattleChoiceRequest choice, { } seat) => _cycle.Offers.Choose(seat, choice),
            (OfferBattlesRequest offering, { } seat) => OfferBattles(seat, offering),
            (StartBattleRequest start, { } seat) => _cycle.StartBattle(seat, start, _seats.IsReady(seat, commitments)),
            (BeatReadyRequest beatReady, { } seat) => _cycle.Offers.BeatReady(seat, beatReady),
            (BeatUnreadyRequest beatUnready, { } seat) => _cycle.Offers.BeatUnready(seat, beatUnready),
            (ExitBattleRequest, { } seat) => _cycle.Offers.Exit(seat),
            (BattleCargoSlotRequest slot, { } seat) => _cycle.Offers.CargoSlot(seat, slot),
            (EditRequest or EditBatchRequest or ReadyRequest or UnreadyRequest, _) when _match.Battles.Busy => new RequestRejected(RejectionReason.BattleInProgress, "A battle is in progress."),
            (EditRequest edit, { } seat) => _seats.Edit(seat, edit, commitments),
            (EditBatchRequest batch, { } seat) => _seats.EditBatch(seat, batch, commitments),
            (ReadyRequest ready, { } seat) => _seats.Commit(seat, ready, commitments),
            (UnreadyRequest unready, { } seat) => _seats.Withdraw(seat, unready, commitments),
            (StageMessageRequest stage, { } seat) => _messageRequests.Stage(seat, stage, DraftsLocked(seat)),
            (CancelMessageRequest cancel, { } seat) => _messageRequests.Cancel(seat, cancel, DraftsLocked(seat)),
            _ => throw new InvalidOperationException($"Unknown request {request.GetType().Name}."),
        };
        if (rejection is not null)
        {
            GameLog.Debug("Rejected a {0}: {1}", request.GetType().Name, rejection.Reason);
            client.Send(rejection);
            if (!ReferenceEquals(before, _match.State) && _claims.SeatOf(client) is { } partlyApplied)
            {
                // A queue edit keeps the entries that fit and refuses the rest, so the seat must see the queue it now has.
                client.Send(_broadcast.SeatView(partlyApplied, _claims.Statuses(commitments, _match.State.Battle)));
            }

            return;
        }

        if ((request is EditRequest { Edit: not DismissMercenaryEdit } or EditBatchRequest || MessageRequests.IsMessageRequest(request)) && _claims.SeatOf(client) is { } editor)
        {
            // Only a dismissal changes what other seats may see, so any other edit, and a batch, which never holds one, answers its own seat alone.
            client.Send(_broadcast.SeatView(editor, _claims.Statuses(commitments, _match.State.Battle)));
            return;
        }

        _cycle.SendViews();
        if (request is ClaimSeatRequest)
        {
            Clocks.SendCurrent(client);
        }
    }

    /// <summary>Seats a client, and takes the seat back from the stand-in commander when it played it.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where a claim changes who plays a seat.</para>
    /// <para>When to use: For a <see cref="ClaimSeatRequest"/>.</para>
    /// <para>Expected outcome: Null when the seat was claimed, otherwise the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="claim">The request.</param>
    private RequestRejected? Claim(ClientConnection client, ClaimSeatRequest claim)
    {
        if (_claims.TryClaim(client, claim.Seat) is { } reason)
        {
            return new RequestRejected(reason, $"{claim.Seat} cannot be claimed.");
        }

        StandIns.Returned(claim.Seat);
        return null;
    }

    /// <summary>Tells whether a connection is the host's own observer.</summary>
    /// <remarks>
    /// <para>Purpose: With no human seat the local observer counts as the host for the options.</para>
    /// <para>When to use: When a change of options arrives or a view is made.</para>
    /// <para>Expected outcome: True for a local connection that observes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The connection.</param>
    private RequestRejected? OfferBattles(SeatId seat, OfferBattlesRequest request)
    {
        _cycle.Offers.Offering(seat, request);
        return null;
    }

    /// <summary>Tells whether a client is a knocked-out player who watches while other humans still play.</summary>
    /// <remarks>
    /// <para>Purpose: Such a watcher is still a player of the match, so the rules for writing messages are the player's.</para>
    /// <para>When to use: Before a message request of an observer is refused.</para>
    /// <para>Expected outcome: True for an observer that holds a seat while a human plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private bool IsPlayerWatching(ClientConnection client) => _claims.SeatOf(client) is not null && _cycle.AnyHumanPlays();

    /// <summary>Says whether a client observes from the host's own process.</summary>
    /// <remarks>
    /// <para>Purpose: Some requests are for the person at the host only.</para>
    /// <para>When to use: By the checks of those requests.</para>
    /// <para>Expected outcome: False for a client that claimed a seat or came over the network.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool IsLocalObserver(ClientConnection client) => client.IsLocal && _observers.Contains(client);

    /// <summary>Says whether Ready keeps a seat from staging or cancelling a message draft.</summary>
    /// <remarks>
    /// <para>Purpose: Ready locks a seat's drafts, as in the reference. The one exception is a party of the open battle, whose drafts go out with the next beat.</para>
    /// <para>When to use: Before a draft is staged or cancelled.</para>
    /// <para>Expected outcome: True for a Ready seat that is not a party of the open battle. A seat that is not Ready is never locked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that asks.</param>
    private bool DraftsLocked(SeatId seat) =>
        _seats.IsReady(seat, _cycle.Commitments) && !_match.Battles.Parties.Contains(seat);
}
