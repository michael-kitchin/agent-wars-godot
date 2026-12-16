using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Relations;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Runner;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions;

/// <summary>The match that the host session plays: the map, the state and the random sources.</summary>
/// <remarks>
/// <para>Purpose: The only class that changes the match state. It applies edits, checks moves, resolves turns and builds views, and it knows nothing of connections or commitments, which the session keeps.</para>
/// <para>When to use: Make one for each session, and call it from the session's loop only.</para>
/// <para>Expected outcome: A state that moves from planning through resolution to the next turn, and ends once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HostedMatch
{
    /// <summary>The settings a hosted match has when no opening names others.</summary>
    /// <remarks>
    /// <para>Purpose: A start that chooses no settings gets these, so every such match is Default size, has fog of war and ends when one side is left or the host's turn limit passes.</para>
    /// <para>When to use: When the opening state is built.</para>
    /// <para>Expected outcome: Medium size (the reference's Default, which doubles the Small caps), last side standing, fog on, and every bonus low from January.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly MatchSettings Settings = MatchOpening.DefaultSettings;

    /// <summary>The match's map.</summary>
    /// <remarks>
    /// <para>Purpose: Every rule and every view needs it, and it never changes.</para>
    /// <para>When to use: Passed to the rules and handed to commanders.</para>
    /// <para>Expected outcome: The map the session was made with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameMap _map;

    /// <summary>The random sources of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies every draw in the reference's order, so the seed replays a match.</para>
    /// <para>When to use: Only turn resolution draws from it.</para>
    /// <para>Expected outcome: The sources the session was made with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly IRandomSources _random;

    /// <summary>Makes the opening state of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat a home in the map's order and its opening units.</para>
    /// <para>When to use: Once, when the session is made.</para>
    /// <para>Expected outcome: A match on turn 1 in the planning phase.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seats">The seats, whose kinds and nicknames the match takes.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="doctrines">The doctrine choice of each seat in seat order, or none for balanced seats.</param>
    /// <param name="diplomacy">The options for messages and agreements, or null for the defaults.</param>
    /// <exception cref="ArgumentException">The map does not take that many seats.</exception>
    public HostedMatch(GameMap map, SeatList seats, uint seed, IRandomSources random, ImmutableArray<DoctrineChoice> doctrines = default, DiplomacySettings? diplomacy = null)
        : this(map, WithDiplomacy(OpeningState(map, seats, seed, random, doctrines), diplomacy), random)
    {
    }

    /// <summary>Puts the options for messages and agreements into an opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Every match used the default options until the console could name others.</para>
    /// <para>When to use: By the constructor above.</para>
    /// <para>Expected outcome: The same state when no options are given, and otherwise the state with them in its settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="diplomacy">The options, or null for the defaults.</param>
    private static MatchState WithDiplomacy(MatchState state, DiplomacySettings? diplomacy) =>
        diplomacy is null ? state : state with { Settings = state.Settings with { Diplomacy = diplomacy } };

    /// <summary>Creates a match whose seats ask for homes, doctrines and nicknames.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen lets a seat ask for a home. The fixed match settings stay.</para>
    /// <para>When to use: By <see cref="Runner.LocalMatch"/>.</para>
    /// <para>Expected outcome: A match in its opening state.</para>
    /// <para>Exceptions: Whatever <see cref="MatchSetup.Create"/> raises for a request it refuses, such as a home that two seats ask for.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="requests">What each seat asks for, in seat order.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources of the match.</param>
    internal HostedMatch(GameMap map, ImmutableArray<SeatRequest> requests, uint seed, IRandomSources random)
        : this(map, OpeningState(map, new MatchOpening(requests, Settings, seed), random), random)
    {
    }

    /// <summary>Opens a match from a checked opening.</summary>
    /// <remarks>
    /// <para>Purpose: The seats, settings and seed arrive as one value, and the settings are checked before anything is created.</para>
    /// <para>When to use: By the local match, and by tests that choose settings.</para>
    /// <para>Expected outcome: A match whose state and views carry those settings. With the default settings the opening is the one the other constructors make.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for a setting that is not offered, naming the option and not its value.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="opening">The seats, settings and seed.</param>
    /// <param name="random">The random sources.</param>
    /// <returns>The match.</returns>
    internal static HostedMatch Create(GameMap map, MatchOpening opening, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(opening);
        return new HostedMatch(map, OpeningState(map, opening.Checked(), random), random);
    }

    /// <summary>Continues a match from a state that is already set up.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test, and later a saved match, start from any state of this map.</para>
    /// <para>When to use: Only from tests and from the constructor above.</para>
    /// <para>Expected outcome: A match in the given state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to continue from.</param>
    /// <param name="random">The random sources.</param>
    /// <exception cref="ArgumentNullException">The map, the state or the random sources are null.</exception>
    internal HostedMatch(GameMap map, MatchState state, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        _map = map;
        _random = random;
        State = state;
        Battles = new BattleRunner(this, map, random);
    }

    /// <summary>The battles of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Holds a turn that waits for battle offers, the battles that are queued and the one that is fought.</para>
    /// <para>When to use: By the session and its requests, to ask whether a battle is in the way.</para>
    /// <para>Expected outcome: Idle in a match with the battles off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal BattleRunner Battles { get; }

    /// <summary>Makes the opening state of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat a home in the map's order and its opening units.</para>
    /// <para>When to use: By the public constructor.</para>
    /// <para>Expected outcome: A match on turn 1 in the planning phase.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seats">The seats, whose kinds and nicknames the match takes.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="doctrines">The doctrine choice of each seat in seat order, or empty for balanced seats.</param>
    /// <exception cref="ArgumentException">The map does not take that many seats.</exception>
    private static MatchState OpeningState(GameMap map, SeatList seats, uint seed, IRandomSources random, ImmutableArray<DoctrineChoice> doctrines)
    {
        ArgumentNullException.ThrowIfNull(seats);
        return OpeningState(map, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind, Doctrine: doctrines.IsDefaultOrEmpty ? DoctrineChoice.Balanced : doctrines[seat.Id.Number - 1], Nickname: seat.Nickname))], seed, random);
    }

    /// <summary>Makes the opening state of a match from what each seat asks for.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that builds the request for the fixed settings.</para>
    /// <para>When to use: By the constructors.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: Whatever <see cref="MatchSetup.Create"/> raises for a request it refuses.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="requests">What each seat asks for.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources of the match.</param>
    private static MatchState OpeningState(GameMap map, ImmutableArray<SeatRequest> requests, uint seed, IRandomSources random) =>
        OpeningState(map, new MatchOpening(requests, Settings, seed), random);

    /// <summary>Makes the opening state of a match from an opening.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that builds the request, whatever the settings.</para>
    /// <para>When to use: By the constructors and by <see cref="Create"/>.</para>
    /// <para>Expected outcome: The opening state, with the random numbers drawn in the reference's order.</para>
    /// <para>Exceptions: Whatever <see cref="MatchSetup.Create"/> raises for a request it refuses.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="opening">The seats, settings and seed.</param>
    /// <param name="random">The random sources of the match.</param>
    private static MatchState OpeningState(GameMap map, MatchOpening opening, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Opening a match on {0} with {1} seats", map.Profile.Id, opening.Seats.Length);
        return MatchSetup.Create(map, new NewMatchRequest(opening.Settings, opening.Seats, opening.Seed), random);
    }

    /// <summary>The orders of this turn's consultations.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation can settle long before the turn resolves, so its orders wait here. Null means that the consultation gave none, and the seat plays its standing orders.</para>
    /// <para>When to use: Filled when a model's plan is applied, and read and emptied when the turn resolves.</para>
    /// <para>Expected outcome: At most one entry for each led seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, OrderSet?> _modelPlans = [];

    /// <summary>The births of the units that the last turn removed, and the records that go beside a view.</summary>
    /// <remarks>
    /// <para>Purpose: Human clients and observers read the Bonuses tooltip of every unit they see.</para>
    /// <para>When to use: Never for an AI side.</para>
    /// <para>Expected outcome: Updated after each resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal BirthLedger Births { get; } = new();

    /// <summary>The seats that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Their orders are gathered when the turn resolves, in place of a committed order set.</para>
    /// <para>When to use: Set once when the session opens.</para>
    /// <para>Expected outcome: Empty when every AI seat is scripted. It has no order of its own, so code that draws random numbers or changes the state goes through the match's seats in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableHashSet<SeatId> _ledSeats = [];

    /// <summary>The match's map.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session hand the map to commanders.</para>
    /// <para>When to use: When a consultation starts.</para>
    /// <para>Expected outcome: The map of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map => _map;

    /// <summary>What the last turn left behind for the commanders, or null before the first turn is resolved.</summary>
    /// <remarks>
    /// <para>Purpose: The next consultations read it to see what happened to them and what others did in sight.</para>
    /// <para>When to use: Read when a model-led seat's turn is opened.</para>
    /// <para>Expected outcome: The facts of the turn that was resolved last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnFacts? LastFacts { get; private set; }

    /// <summary>Names the seats that models lead.</summary>
    /// <remarks>
    /// <para>Purpose: A led seat's orders come from its consultation and its standing orders, and the turn writes the commander memory of each.</para>
    /// <para>When to use: Once, when the session is made.</para>
    /// <para>Expected outcome: The set is replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The led seats.</param>
    public void SetLedSeats(IEnumerable<SeatId> seats) => _ledSeats = [.. seats];

    /// <summary>Changes who leads one seat, and drops its plan of this turn.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's lead and its plan change together, because the turn gathers a led seat's orders from its model plan and a built-in seat's from its commitment.</para>
    /// <para>When to use: On the loop, only while the seat has no commitment: withdraw it first.</para>
    /// <para>Expected outcome: The seat is led or not, and no plan of this turn is kept for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="led">Whether a model leads it from now on.</param>
    internal void SetLead(SeatId seat, bool led)
    {
        _ledSeats = led ? _ledSeats.Add(seat) : _ledSeats.Remove(seat);
        _modelPlans.Remove(seat);
    }

    /// <summary>Changes the doctrine or the nickname of an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Both live in the match state, and the next consultation reads them.</para>
    /// <para>When to use: On the loop, for an active AI seat.</para>
    /// <para>Expected outcome: The seat has the doctrine when one is given, and the nickname cleaned as at the start of a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="doctrine">The doctrine, or null to keep it.</param>
    /// <param name="nickname">The nickname as typed, or null for none.</param>
    internal void Describe(SeatId seat, SeatDoctrine? doctrine, string? nickname) =>
        State = State.WithSeat(seat, current => current with { Doctrine = doctrine ?? current.Doctrine, Nickname = Nicknames.ForAiSeat(nickname, current.Home.DisplayName) });

    /// <summary>Decides by policy whether a led seat is consulted, and stores what the decision changed.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the evaluation on the live state, on the loop's thread, before the talks. It changes the seat's memory whether or not a consultation follows, so the state is stored here and the workspace is made later from the live state.</para>
    /// <para>When to use: At the start of each turn for each led seat that is still in the match.</para>
    /// <para>Expected outcome: The decision. The seat's changed memory is in the live state.</para>
    /// <para>Exceptions: An argument null exception when the seat's entry is missing.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="led">The seat's commander and rule.</param>
    internal ConsultDecision EvaluateConsultation(SeatId seat, ModelSeat led)
    {
        ArgumentNullException.ThrowIfNull(led);
        ConsultDecision decision = ConsultOpening.Evaluate(_map, State, seat, LastFacts, led.Mode, led.Commander.Settings);
        MatchSeat evaluated = decision.State.Seats.First(candidate => candidate.Id == seat);
        State = State.WithSeat(seat, _ => evaluated);
        return decision;
    }

    /// <summary>Makes the workspace of a led seat from the live state.</summary>
    /// <remarks>
    /// <para>Purpose: Runs on the live state after the talks, so the prompt shows what the talks stored and the campaign spares the pact partners that they made.</para>
    /// <para>When to use: Once for each led seat, after its evaluation and after the round of talks, if there was one.</para>
    /// <para>Expected outcome: A workspace when the policy or an unread message calls for a consultation. Otherwise only the seat's own planning.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="led">The seat's commander and rule.</param>
    /// <param name="decision">What <see cref="EvaluateConsultation"/> decided.</param>
    internal ConsultOpened BeginConsultation(SeatId seat, ModelSeat led, ConsultDecision decision)
    {
        ArgumentNullException.ThrowIfNull(led);
        return ConsultOpening.Begin(_map, State, seat, decision, led.Commander.Settings);
    }

    /// <summary>Writes a draft for a human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the message rules and keeps the draft. Human messages do not depend on the option for AI messages.</para>
    /// <para>When to use: On a stage request that passed the session's checks.</para>
    /// <para>Expected outcome: Null when the draft was kept, or the refusal's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that writes.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="text">The text as typed.</param>
    internal string? StageMessage(SeatId seat, SeatId? to, string? text)
    {
        DraftResult result = HumanDrafts.Stage(State, true, seat, to, text);
        if (result.Refusal is null)
        {
            State = result.State;
        }

        return result.Refusal;
    }

    /// <summary>Changes the match's options.</summary>
    /// <remarks>
    /// <para>Purpose: Applies a change that the host seat made to the live match: the options for messages and agreements, or the rules. Results that are stored later follow the options in force then.</para>
    /// <para>When to use: On a change request that passed the session's checks, on the loop's thread.</para>
    /// <para>Expected outcome: The state is what the change makes of it.</para>
    /// <para>Exceptions: An argument null exception when the change is missing.</para>
    /// </remarks>
    /// <param name="change">The change.</param>
    internal void ChangeOptions(Func<MatchState, MatchState> change) => State = (change ?? throw new ArgumentNullException(nameof(change)))(State);

    /// <summary>Takes back a human seat's draft.</summary>
    /// <remarks>
    /// <para>Purpose: Deletes the draft from the seat to the recipient, if there is one.</para>
    /// <para>When to use: On a cancel request that passed the session's checks.</para>
    /// <para>Expected outcome: The draft is gone. Nothing changes when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that wrote it.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    internal void CancelMessage(SeatId seat, SeatId? to) => State = HumanDrafts.Cancel(State, seat, to);

    /// <summary>Stores the results of a round of talks.</summary>
    /// <remarks>
    /// <para>Purpose: Only this class changes the state, so the loop hands the results here. The options in force now decide what is stored.</para>
    /// <para>When to use: On the loop, when a round of talks settles.</para>
    /// <para>Expected outcome: The live state holds the messages, stances and agreements. The result names what each seat stored.</para>
    /// <para>Exceptions: An argument null exception when the results are missing.</para>
    /// </remarks>
    /// <param name="turn">The turn of the talks.</param>
    /// <param name="results">The results by seat number.</param>
    internal TalkStored StoreTalkRound(int turn, ImmutableSortedDictionary<int, TalkResult> results)
    {
        TalkStored stored = TalkResults.Store(_map, State, turn, results, _random);
        State = stored.State;
        return stored;
    }

    /// <summary>The whole truth of the match, which no client may see in full.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the state that only this class changes.</para>
    /// <para>When to use: Read by the session for the turn number and the phase. Never send it.</para>
    /// <para>Expected outcome: An immutable value, replaced by each edit and each resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State
    {
        get => _state!;
        private set => _state = _state is null ? value : value with { Relations = RelationsRecorder.Changed(value.Relations, _state, value) };
    }

    /// <summary>The state behind <see cref="State"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the setter compare the new state with the one it replaces, so every change of an agreement reaches the history.</para>
    /// <para>When to use: Only through <see cref="State"/>.</para>
    /// <para>Expected outcome: Null until the match is opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchState? _state;

    /// <summary>The result of the turn that resolved last.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the playbacks until the session has sent them.</para>
    /// <para>When to use: After <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: Null before the first turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnResult? LastResult { get; private set; }

    /// <summary>Tells whether the match has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the session's loop.</para>
    /// <para>When to use: After each resolution.</para>
    /// <para>Expected outcome: True once the state is in its ended phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEnded => State.Phase == MatchPhase.Ended;

    /// <summary>Tells whether a seat is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out is not waited for, not consulted and cannot edit.</para>
    /// <para>When to use: Before waiting for, consulting or accepting a plan from a seat.</para>
    /// <para>Expected outcome: True for a seat that has not been knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsActive(SeatId seat) => State.Seats.Any(candidate => candidate.Id == seat && candidate.IsActive);

    /// <summary>Builds the view of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Enforces fog of war: a seat gets only what it may know, and a knocked-out seat gets the same projection.</para>
    /// <para>When to use: For each seat after each change it can see.</para>
    /// <para>Expected outcome: The seat's view.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public MatchView ViewFor(SeatId seat) => MatchViewProjection.For(_map, State, seat);

    /// <summary>Applies one edit for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the edit rules and keeps the result.</para>
    /// <para>When to use: For a human's edit message and for each edit of an AI plan.</para>
    /// <para>Expected outcome: Null when the edit was applied in full, or the reason text. An edit that was only partly applied keeps the part and still gives the reason.</para>
    /// </remarks>
    /// <param name="seat">The seat that edits.</param>
    /// <param name="edit">The edit. Null, which a faulty client or commander can send, is refused.</param>
    public string? ApplyEdit(SeatId seat, SeatEdit? edit)
    {
        if (edit is null)
        {
            GameLog.Debug("{0} sent an empty edit", seat);
            return "The edit is empty.";
        }

        GameLog.Debug("{0} edits with {1}", seat, edit.GetType().Name);
        try
        {
            EditResult result = SeatEdits.Apply(_map, State, seat, edit);
            State = result.State;
            return result.Refusal;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException or NullReferenceException)
        {
            // An edit from outside is untrusted, and a malformed one must refuse itself and not stop the match.
            GameLog.Error(exception, "An edit of {0} could not be applied", seat);
            return "That edit could not be applied.";
        }
    }

    /// <summary>Checks a human's explicit orders as a whole.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a player the reason for the first bad order, or for two orders of one kind for one unit, so the plan can be fixed. The set comes from outside, so it is normalized first.</para>
    /// <para>When to use: On a human's Ready.</para>
    /// <para>Expected outcome: Null when every order is legal and no unit has two of a kind, or the first reason. A reason never says more than the seat's view does.</para>
    /// </remarks>
    /// <param name="seat">The seat that orders.</param>
    /// <param name="orders">The orders.</param>
    public string? FindOrderProblem(SeatId seat, OrderSet orders)
    {
        GameLog.Debug("Checking {0} moves and other orders of {1}", orders.Moves.IsDefault ? 0 : orders.Moves.Length, seat);
        return OrderRules.FindProblem(_map, State, seat, orders.Normalized());
    }

    /// <summary>Applies an AI seat's plan, dropping each bad row.</summary>
    /// <remarks>
    /// <para>Purpose: A faulty or hasty commander cannot stop a match or spoil its seat's whole plan. Each edit is applied in order, and then each order is kept only if it is legal and is the first of its kind for its unit.</para>
    /// <para>When to use: When an AI seat's consultation settles for the current turn.</para>
    /// <para>Expected outcome: The legal orders. Each dropped row is logged with its seat and reason and nothing more.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="edits">The planned edits.</param>
    /// <param name="orders">The planned orders.</param>
    public OrderSet ApplyAiPlan(SeatId seat, ImmutableArray<SeatEdit> edits, OrderSet orders)
    {
        GameLog.Debug("Applying the plan of {0}: {1} edits", seat, edits.IsDefault ? 0 : edits.Length);
        foreach (SeatEdit edit in edits.IsDefault ? [] : edits)
        {
            if (ApplyEdit(seat, edit) is { } refusal)
            {
                GameLog.Info("Dropped an edit of the commander of {0} on turn {1}: {2}", seat, State.TurnNumber, refusal);
            }
        }

        // The unit stays off its carrier even when KeepLegal then drops its move. That is the reference's bug, copied on purpose.
        (MatchState unloaded, OrderSet unloadedOrders) = AshoreRules.UnloadForMoves(_map, State, seat, (orders ?? OrderSet.Empty).Normalized());
        State = unloaded;
        KeptOrders kept = OrderRules.KeepLegal(_map, State, seat, unloadedOrders);
        foreach (string problem in kept.Problems)
        {
            GameLog.Info("Dropped an order of the commander of {0} on turn {1}: {2}", seat, State.TurnNumber, problem);
        }

        return kept.Orders;
    }

    /// <summary>Applies the plan of a model-led seat to the live state.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the seat's own part of the consultation into the live state, where humans edited meanwhile, and keeps the orders for the turn. The orders are not checked again, because the reply's own checks were made.</para>
    /// <para>When to use: When a model-led seat's consultation settles for the current turn.</para>
    /// <para>Expected outcome: An empty set of orders, which marks the seat as committed. Its real orders are gathered when the turn resolves. A plan that cannot be put into the state changes nothing, and the seat plays as one that was not consulted.</para>
    /// <para>Exceptions: An argument null exception when the plan is missing.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="plan">The plan.</param>
    public OrderSet ApplyAiPlan(SeatId seat, ModelPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        GameLog.Debug("Applying the model plan of {0}, orders {1}", seat, plan.Orders is not null);
        try
        {
            State = plan.Planning.PutInto(_map, State);
            _modelPlans[seat] = plan.Orders;
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The plan of {0} on turn {1} could not be applied", seat, State.TurnNumber);
        }

        return OrderSet.Empty;
    }

    /// <summary>Resolves the turn with the committed orders.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the strategic turn: orders, combat, control, production, hires and the end-of-turn rules. It stops before the melee when a seat is offered a battle, and <see cref="BattleRunner"/> holds the turn until the offers are answered.</para>
    /// <para>When to use: When every seat that counts has committed.</para>
    /// <para>Expected outcome: True with the state of the next turn, or an ended match. False when the turn waits for the answers to its battle offers.</para>
    /// </remarks>
    /// <param name="orders">The orders of each seat that committed.</param>
    public bool Resolve(IReadOnlyDictionary<SeatId, OrderSet> orders)
    {
        GameLog.Debug("Resolving turn {0}", State.TurnNumber);
        Dictionary<SeatId, OrderSet> complete = new(orders);
        State = TurnDelivery.DeliverDrafts(State, orders.Keys);
        MatchState gathered = State;
        foreach (SeatId seat in State.Seats.Where(candidate => candidate.IsActive && _ledSeats.Contains(candidate.Id)).Select(candidate => candidate.Id))
        {
            (gathered, complete[seat]) = OrderGathering.Gather(_map, gathered, seat, _modelPlans.GetValueOrDefault(seat));
        }

        PausedTurn paused = StrategicTurn.ResolveToMelee(gathered, _map, complete, _random, _ledSeats);
        if (Battles.Hold(gathered, paused))
        {
            return false;
        }

        Conclude(gathered, StrategicTurn.Finish(paused, ImmutableHashSet<HexCell>.Empty, _random));
        return true;
    }

    /// <summary>Takes the result of a resolved turn into the match.</summary>
    /// <remarks>
    /// <para>Purpose: The end of the resolution, whether the turn ran at once or waited for battle offers.</para>
    /// <para>When to use: By <see cref="Resolve"/> and by <see cref="BattleRunner"/> when the last offer is answered.</para>
    /// <para>Expected outcome: The state of the next turn, with the playbacks and facts of the turn kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gathered">The state the resolution started from.</param>
    /// <param name="result">The result of the turn.</param>
    internal void Conclude(MatchState gathered, TurnResult result)
    {
        LastResult = result;
        Births.Note(gathered, result.State);
        MatchState resolved = HumanDrafts.Prune(result.State);
        State = resolved with { Relations = RelationsRecorder.Resolved(resolved.Relations, State, resolved, result.FullPlayback) };
        LastFacts = result.Facts;
        _modelPlans.Clear();
    }

    /// <summary>Puts a state in the place of the match's own.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="BattleRunner"/> start and end a battle, which change the state outside a resolution.</para>
    /// <para>When to use: Only by the runner.</para>
    /// <para>Expected outcome: The state is the one given, with changes of agreements recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The new state.</param>
    internal void Adopt(MatchState state) => State = state;

    /// <summary>Ends the match at the host's turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the seats still in and records the end by the host.</para>
    /// <para>When to use: When the turn number passes the limit and the match has not ended.</para>
    /// <para>Expected outcome: An ended match.</para>
    /// </remarks>
    public void EndByHost()
    {
        GameLog.Debug("Ending the match at the turn limit on turn {0}", State.TurnNumber);
        State = TurnLifecycle.EndByHost(State);
    }
}
