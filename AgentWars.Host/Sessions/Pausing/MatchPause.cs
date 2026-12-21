using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.Clocks;

namespace AgentWars.Host.Sessions.Pausing;

/// <summary>Holds the match while it waits for a player who dropped, or for anybody.</summary>
/// <remarks>
/// <para>Purpose: Decides, from who is connected and what the person in control answered, whether the match may resolve a turn or a beat, tells the seated clients, saves the match when a pause begins, and takes absent seats out of a battle when the person in control says so.</para>
/// <para>When to use: Only the session's loop touches it. <see cref="Reconcile"/> runs at the top of every pass, before the clocks.</para>
/// <para>Expected outcome: <see cref="Holds"/> is true while a seat that the match waits for is away, or while no human is connected. A pause begins only with a drop: a session whose first player has not come yet, solo play, and a match whose human seats were all handed over never pause.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">What the pause reads and acts on.</param>
internal sealed class MatchPause(PauseParts parts)
{
    /// <summary>The two minutes after which other seated players may answer on a dedicated host.</summary>
    private static readonly TimeSpan AnswerWait = TimeSpan.FromMinutes(2);

    /// <summary>What the person in control answered for each seat that is away.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the answers until the player returns.</para>
    /// <para>When to use: Changed by answers, the switch and <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: Only explicit answers. A seat that plays standing orders because of the option alone has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, DropAnswer> _answers = [];

    /// <summary>The seats that the match waits for if they drop.</summary>
    /// <remarks>
    /// <para>Purpose: The switch of the Players tab outlives a return.</para>
    /// <para>When to use: Changed by <see cref="WaitForPlayerRequest"/>.</para>
    /// <para>Expected outcome: A seat is in it until the switch is turned off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<SeatId> _switch = [];

    /// <summary>The seats that were opened to anyone, and so raise no question.</summary>
    /// <remarks>
    /// <para>Purpose: A released or removed seat is not a dropped one.</para>
    /// <para>When to use: Changed by <see cref="Opened"/> and <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: A seat leaves it when somebody holds it again or it is out of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<SeatId> _opened = [];

    /// <summary>The seats whose player dropped, with the time of the drop.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a dropped seat from one that nobody has claimed yet.</para>
    /// <para>When to use: Rebuilt by <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: Active human seats that were claimed once, are vacant and were not opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, DateTimeOffset> _dropped = [];

    /// <summary>The seats with an open question when the two minutes began.</summary>
    /// <remarks>
    /// <para>Purpose: A new question starts the two minutes again.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: The seats of the last open questions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HashSet<SeatId> _asked = [];

    /// <summary>The countdown of the two minutes.</summary>
    /// <remarks>
    /// <para>Purpose: Runs on the session's time, apart from the turn timer.</para>
    /// <para>When to use: By <see cref="Reconcile"/> and <see cref="Take"/>.</para>
    /// <para>Expected outcome: Active only on a dedicated host while a question is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionClock _window = new(ClockSlot.AnswerWindow, parts.Time, parts.Post);

    /// <summary>Whether the two minutes have passed with the question open.</summary>
    private bool _othersMayAnswer;

    /// <summary>Whether the last pass held the match.</summary>
    private bool _holds;

    /// <summary>Whether the last pass found nobody connected.</summary>
    private bool _wasEmpty;

    /// <summary>When the facts last became active.</summary>
    private DateTimeOffset? _since;

    /// <summary>What was last told to the clients.</summary>
    private PauseFacts _told = PauseFacts.Idle;

    /// <summary>The clients that could answer when it was last told.</summary>
    private ClientConnection[] _answerers = [];

    /// <summary>The clients that held a seat when it was last told.</summary>
    private ClientConnection[] _audience = [];

    /// <summary>Whether the match plays no turn, beat or battle now.</summary>
    /// <remarks>
    /// <para>Purpose: The turn cycle resolves, starts consultations and starts battles only while this is false.</para>
    /// <para>When to use: By the turn cycle and the clocks.</para>
    /// <para>Expected outcome: The result of the last <see cref="Reconcile"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Holds => _holds;

    /// <summary>Tells the pause that a seat was opened to anyone.</summary>
    /// <remarks>
    /// <para>Purpose: A released or removed seat raises no question, and leaves a battle that waits for it.</para>
    /// <para>When to use: By the release and the removal of a player.</para>
    /// <para>Expected outcome: The seat is no longer waited for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Opened(SeatId seat)
    {
        _opened.Add(seat);
        _answers.Remove(seat);
        _dropped.Remove(seat);
    }

    /// <summary>Takes the end of the two minutes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the other seated players of a dedicated host answer.</para>
    /// <para>When to use: For a <see cref="ClockElapsed"/> of the session.</para>
    /// <para>Expected outcome: True when the event was this clock's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The event.</param>
    public bool Take(ClockElapsed elapsed)
    {
        if (!_window.Take(elapsed))
        {
            return false;
        }

        _othersMayAnswer = true;
        return true;
    }

    /// <summary>Brings the pause up to date with who is connected and what was answered.</summary>
    /// <remarks>
    /// <para>Purpose: Works out whether the match is held, saves it when a pause begins, leaves a battle that the person in control gave up, and tells the clients.</para>
    /// <para>When to use: At the top of each pass of the loop.</para>
    /// <para>Expected outcome: True when a battle ended, so that the views must be sent again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Reconcile()
    {
        DateTimeOffset now = parts.Time.GetUtcNow();
        MatchState state = parts.Match.State;
        Seat[] humans = [.. parts.Seating.Humans];
        Refresh(humans, now);
        bool ask = state.Settings.Humans.PlayerDrops == PlayerDrops.AskHost;
        List<SeatId> waiting = [];
        List<SeatId> questions = [];
        foreach (SeatId seat in _dropped.Keys.OrderBy(seat => seat.Number))
        {
            DropAnswer? answer = AnswerOf(seat);
            if (answer == DropAnswer.Wait)
            {
                waiting.Add(seat);
            }
            else if (answer is null && ask)
            {
                waiting.Add(seat);
                questions.Add(seat);
            }
        }

        ImmutableArray<SeatId> battleSeats = BattleSeats([.. humans.Where(seat => seat.Kind == SeatKind.Human)]);
        questions.AddRange(battleSeats.Where(seat => _dropped.ContainsKey(seat) && AnswerOf(seat) is null && !questions.Contains(seat)));
        bool left = LeaveBattle(battleSeats);
        bool nobody = NobodyConnected(humans);
        bool resumed = _wasEmpty && !nobody;
        _wasEmpty = nobody;
        bool holds = waiting.Count > 0 || nobody;
        if (holds && !_holds)
        {
            GameLog.Info("The match is paused");
            parts.Keeper.Keep();
        }
        else if (!holds && _holds)
        {
            GameLog.Info("The match is no longer paused");
        }

        _holds = holds;
        Restart(questions);
        Publish(Facts(holds, nobody && waiting.Count == 0, waiting, questions, battleSeats, now), resumed);
        return left;
    }

    /// <summary>Handles an answer or a switch from a client.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that checks who may answer, and what.</para>
    /// <para>When to use: For an <see cref="AnswerDropRequest"/> or a <see cref="WaitForPlayerRequest"/>.</para>
    /// <para>Expected outcome: Null when it was taken, or the refusal for the client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? Handle(ClientConnection client, ClientMessage request)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);
        SeatId? seat = parts.Claims.SeatOf(client);
        if (seat is null)
        {
            return new RequestRejected(RejectionReason.NoSeat, "Claim a seat first.");
        }

        return request switch
        {
            AnswerDropRequest answer when !CanAnswer(client) => new RequestRejected(RejectionReason.NotHostSeat, "Only the host can answer for a player who dropped."),
            AnswerDropRequest answer => Answer(answer),
            WaitForPlayerRequest when !parts.Control.Controls(client, seat) => new RequestRejected(RejectionReason.NotHostSeat, "Only the host can choose to wait for a player."),
            WaitForPlayerRequest wait => Switch(wait),
            _ => throw new InvalidOperationException($"Unknown request {request.GetType().Name}."),
        };
    }

    /// <summary>Applies an answer.</summary>
    /// <remarks>
    /// <para>Purpose: Records what to do for a dropped seat, or a seat that a battle waits for.</para>
    /// <para>When to use: By <see cref="Handle"/>.</para>
    /// <para>Expected outcome: Null when recorded, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private RequestRejected? Answer(AnswerDropRequest request)
    {
        if (request.Answer == DropAnswer.StandIn && !parts.StandIns.IsSetUp)
        {
            return new RequestRejected(RejectionReason.NoStandIn, "No stand-in commander is set up.");
        }

        if (!_dropped.ContainsKey(request.Seat) || parts.Seating.IsStandIn(request.Seat))
        {
            return new RequestRejected(RejectionReason.NoQuestion, $"Nothing waits for {request.Seat}.");
        }

        if (request.Answer == DropAnswer.StandIn && parts.StandIns.Choose(request.Seat) is { } refused)
        {
            return refused;
        }

        if (request.Answer != DropAnswer.StandIn)
        {
            parts.StandIns.Cancel(request.Seat);
        }

        _answers[request.Seat] = request.Answer;
        GameLog.Info("{0} was answered: {1}", request.Seat, request.Answer);
        return null;
    }

    /// <summary>Applies the switch for waiting for a seat's player.</summary>
    /// <remarks>
    /// <para>Purpose: Works under either option, before or after a drop.</para>
    /// <para>When to use: By <see cref="Handle"/>.</para>
    /// <para>Expected outcome: Null when recorded, or a refusal for a seat that is not an active human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private RequestRejected? Switch(WaitForPlayerRequest request)
    {
        if (parts.Seating.Current.Find(request.Seat) is not { } row || !parts.Seating.CountsAsHuman(row) || !parts.Match.IsActive(request.Seat))
        {
            return new RequestRejected(RejectionReason.NoQuestion, $"{request.Seat} is not a seat that a player holds.");
        }

        if (request.Wait)
        {
            _switch.Add(request.Seat);
        }
        else
        {
            _switch.Remove(request.Seat);
        }

        if (_dropped.ContainsKey(request.Seat))
        {
            parts.StandIns.Cancel(request.Seat);
            _answers[request.Seat] = request.Wait ? DropAnswer.Wait : DropAnswer.StandingOrders;
        }

        return null;
    }

    /// <summary>The answer in force for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: An explicit answer wins over the switch.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: Null when nobody answered and the switch is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private DropAnswer? AnswerOf(SeatId seat) =>
        _answers.TryGetValue(seat, out DropAnswer answer) ? answer : _switch.Contains(seat) ? DropAnswer.Wait : null;

    /// <summary>Tells whether a client may answer now.</summary>
    /// <remarks>
    /// <para>Purpose: The person in control may. On a dedicated host the other seated players may too once the two minutes have passed.</para>
    /// <para>When to use: By <see cref="Handle"/> and when the pause speaks.</para>
    /// <para>Expected outcome: True when the client may send an answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private bool CanAnswer(ClientConnection client)
    {
        SeatId? seat = parts.Claims.SeatOf(client);
        return parts.Control.Controls(client, seat) || (parts.Control.Dedicated && _othersMayAnswer && seat is not null);
    }

    /// <summary>Rebuilds the dropped seats and forgets what no longer applies.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that somebody holds again, or that left the match, has no answer.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: <see cref="_dropped"/> holds the seats that are away now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="humans">The human seats.</param>
    /// <param name="now">The time.</param>
    private void Refresh(Seat[] humans, DateTimeOffset now)
    {
        HashSet<SeatId> away = [];
        foreach (Seat seat in humans)
        {
            bool active = parts.Match.IsActive(seat.Id);
            if (!parts.Claims.IsAway(seat) || !active)
            {
                _answers.Remove(seat.Id);
                _opened.Remove(seat.Id);
            }
            else if (parts.Claims.WasClaimed(seat.Id) && !_opened.Contains(seat.Id))
            {
                away.Add(seat.Id);
            }
        }

        foreach (SeatId gone in _dropped.Keys.Where(seat => !away.Contains(seat)).ToArray())
        {
            _dropped.Remove(gone);
        }

        foreach (SeatId seat in away)
        {
            _dropped.TryAdd(seat, now);
        }

        foreach (SeatId stale in _answers.Keys.Where(seat => !away.Contains(seat)).ToArray())
        {
            _answers.Remove(stale);
        }

        foreach (SeatId stale in _opened.Where(seat => humans.All(row => row.Id != seat)).ToArray())
        {
            _opened.Remove(stale);
        }
    }

    /// <summary>The human parties of an open battle that waits for them.</summary>
    /// <remarks>
    /// <para>Purpose: A battle whose human parties have all gone waits for one of them.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: Empty when no battle waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="humans">The human seats.</param>
    private ImmutableArray<SeatId> BattleSeats(Seat[] humans) =>
        parts.Match.State.Battle is { } battle && parts.Claims.BattleWaitsForReturn(battle)
            ? [.. humans.Where(seat => battle.IsParty(Owner.Of(seat.Id))).Select(seat => seat.Id).OrderBy(seat => seat.Number)]
            : [];

    /// <summary>Takes the absent seats out of a battle when each was given up on purpose.</summary>
    /// <remarks>
    /// <para>Purpose: With other people waiting, a battle must not hold them for ever, and a human-against-AI battle has no beat limit. Only an explicit answer or an opened seat counts, so that the default keeps the battle for its players.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: True when the battle ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The human parties that wait.</param>
    private bool LeaveBattle(ImmutableArray<SeatId> seats)
    {
        if (seats.IsDefaultOrEmpty || !seats.All(seat => _opened.Contains(seat) || (_answers.TryGetValue(seat, out DropAnswer answer) && answer == DropAnswer.StandingOrders)))
        {
            return false;
        }

        bool ended = BattleLeaving.Leave(parts.Match, parts.Keeper, seats);
        if (ended)
        {
            GameLog.Info("The seats of a battle that waited for them left it");
            parts.Keeper.Keep();
        }

        return ended;
    }

    /// <summary>Tells whether no human is connected in a match that pauses for it.</summary>
    /// <remarks>
    /// <para>Purpose: The Pause on disconnect option. A person counts as connected when their client holds a human seat, also a knocked-out one.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: False before anybody has connected, when no active human seat is left, and for a match with AI seats under the all-human option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="humans">The human seats.</param>
    private bool NobodyConnected(Seat[] humans)
    {
        if (parts.Claims.Holders.Count > 0 || !parts.Claims.AnyClaimed || !humans.Any(seat => parts.Match.IsActive(seat.Id)))
        {
            return false;
        }

        return parts.Match.State.Settings.Humans.PauseOnDisconnect == PauseOnDisconnect.AnyMatch || parts.Seating.Current.Seats.All(parts.Seating.CountsAsHuman);
    }

    /// <summary>Starts the two minutes again when a new question opened, and stops them when none is open.</summary>
    /// <remarks>
    /// <para>Purpose: On a dedicated host the other players answer after two minutes without an answer.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: The clock runs only while a question is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="questions">The seats with an open question.</param>
    private void Restart(List<SeatId> questions)
    {
        if (!parts.Control.Dedicated)
        {
            return;
        }

        HashSet<SeatId> open = [.. questions];
        bool added = open.Any(seat => !_asked.Contains(seat));
        _asked = open;
        if (open.Count == 0)
        {
            _window.Clear();
            _othersMayAnswer = false;
        }
        else if (added)
        {
            _window.Clear();
            _window.Start(AnswerWait);
            _othersMayAnswer = false;
        }
    }

    /// <summary>Makes the facts of this pass.</summary>
    /// <remarks>
    /// <para>Purpose: Collects what the clients are told.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: Idle when nothing waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="holds">Whether the match is held.</param>
    /// <param name="empty">Whether it waits for nobody in particular.</param>
    /// <param name="waiting">The seats the match waits for.</param>
    /// <param name="questions">The seats with an open question.</param>
    /// <param name="battle">The seats a battle waits for.</param>
    /// <param name="now">The time.</param>
    private PauseFacts Facts(bool holds, bool empty, List<SeatId> waiting, List<SeatId> questions, ImmutableArray<SeatId> battle, DateTimeOffset now)
    {
        ImmutableArray<SeatId> seats = [.. waiting.Concat(questions).Concat(battle.Where(seat => _dropped.ContainsKey(seat))).Distinct().OrderBy(seat => seat.Number)];
        PauseCause cause = empty ? PauseCause.NobodyConnected : seats.IsEmpty ? PauseCause.None : PauseCause.WaitingForSeats;
        if (cause == PauseCause.None)
        {
            _since = null;
            return PauseFacts.Idle;
        }

        _since ??= now;
        return new PauseFacts(holds, cause, seats, questions.Count > 0, _since);
    }

    /// <summary>Sends the facts to the seated clients when they or the clients changed.</summary>
    /// <remarks>
    /// <para>Purpose: A match that nobody dropped out of sends nothing. A client that attaches during a pause gets the message because the audience changed.</para>
    /// <para>When to use: By <see cref="Reconcile"/>.</para>
    /// <para>Expected outcome: One message for each seated client, with its own right to answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts.</param>
    /// <param name="resumed">Whether this is the first return after a pause with nobody in it.</param>
    private void Publish(PauseFacts facts, bool resumed)
    {
        ClientConnection[] audience = [.. parts.Claims.Holders.Select(pair => pair.Value)];
        ClientConnection[] answerers = [.. audience.Where(CanAnswer)];
        if (!facts.Active && !_told.Active)
        {
            return;
        }

        if (!resumed && facts.Same(_told) && audience.SequenceEqual(_audience) && answerers.SequenceEqual(_answerers))
        {
            return;
        }

        _told = facts;
        _audience = audience;
        _answerers = answerers;
        foreach (ClientConnection client in audience)
        {
            client.Send(new PauseUpdate(facts.Paused, facts.Cause, facts.Seats, facts.QuestionOpen, facts.Since, answerers.Contains(client), resumed));
        }
    }
}
