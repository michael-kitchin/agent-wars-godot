using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Decides when a commander is consulted.</summary>
/// <remarks>
/// <para>Purpose: Replays the events of every exported consultation and covers the cases that the export does not hold: an idle seat, a seat with orders and no enemy in sight, every-turn mode and the dead man's turn.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultEventsTests
{
    /// <summary>Writes a JSON value as compact text with the keys of every object in ordinal order.</summary>
    /// <remarks>
    /// <para>Purpose: The export and the port list the keys of a row in different orders, so rows are compared as text only after the keys are put in one order.</para>
    /// <para>When to use: By Of for each row type and by the comparison of the exported overrides and subscriptions.</para>
    /// <para>Expected outcome: A compact JSON string. Objects are sorted by key at every depth, arrays keep their order, and null becomes the text null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The JSON value, or null.</param>
    private static string Canonical(JsonNode? node) => node switch
    {
        JsonObject record => "{" + string.Join(",", record.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"\"{pair.Key}\":{Canonical(pair.Value)}")) + "}",
        JsonArray list => "[" + string.Join(",", list.Select(Canonical)) + "]",
        null => "null",
        _ => node.ToJsonString(),
    };

    /// <summary>Writes an override row in the shape the export uses.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the overrides that the port fires be compared with the exported ones as text.</para>
    /// <para>When to use: By the replay of the exported consultations.</para>
    /// <para>Expected outcome: The canonical JSON of the row: its type, plus the unit, the turns since, and the four attacker and target counts only when the row has them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The override that the port fired.</param>
    private static string Of(ConsultOverride row)
    {
        JsonObject record = new() { ["type"] = row.Type };
        if (row.Unit is { } unit)
        {
            record["unitId"] = unit.ToString();
        }

        if (row.TurnsSince is { } since)
        {
            record["turnsSince"] = since;
        }

        if (row.AttackersBefore is { } before)
        {
            record["aiAttackersBefore"] = before;
            record["aiAttackersAfter"] = row.AttackersAfter;
            record["hittableHumansBefore"] = row.TargetsBefore;
            record["hittableHumansAfter"] = row.TargetsAfter;
        }

        return Canonical(record);
    }

    /// <summary>Writes a fired subscription row in the shape the export uses.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the subscriptions that the port fires be compared with the exported ones as text.</para>
    /// <para>When to use: By the replay of the exported consultations.</para>
    /// <para>Expected outcome: The canonical JSON of the row: its event and parameters, plus the unit when the row has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The subscription that the port fired.</param>
    private static string Of(FiredSubscription row)
    {
        JsonObject record = new() { ["event"] = row.Event, ["params"] = row.Parameters.DeepClone() };
        if (row.Unit is { } unit)
        {
            record["unitId"] = unit.ToString();
        }

        return Canonical(record);
    }

    /// <summary>Evaluates the consultation events for every exported consultation and compares them with the export.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the event rules of the reference: which overrides and subscriptions fire, in what order, whether the seat is consulted, and what the evaluation changes in the seat's memory.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: 140 consultations are checked, 7 of them with a failed call, and none differs in its overrides, its subscriptions, its decision to consult or its tables after the evaluation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedConsultationFiresTheSameEventsInTheSameOrder()
    {
        EventsRun run = Run(ExportedAi.MatchNames, ExportedAi.Match, false);

        Assert.Equal(140, run.Consultations);
        Assert.Equal(7, run.FailedCalls);
        Assert.Equal(0, run.Evaluations);
        Assert.True(run.Differences.Count == 0, $"{run.Differences.Count} differences in {run.Consultations} consultations:\n{string.Join("\n", run.Differences.Take(20))}");
    }

    /// <summary>Evaluates the events of the four talk matches, at each consultation and at each talk step.</summary>
    /// <remarks>
    /// <para>Purpose: With messages on, an unread message also calls for a consultation, so the decision comes from the consultation opening. The talk steps hold an evaluation for every seat, which the other exports lack.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: 106 consultations and the 106 evaluations of the 36 talk steps are checked, and none differs in its overrides, its subscriptions, its decision to consult or its tables after the evaluation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTalkConsultationAndEvaluationFiresTheSameEvents()
    {
        EventsRun run = Run(ExportedTalk.MatchNames, ExportedTalk.Match, true);

        Assert.Equal(106, run.Consultations);
        Assert.Equal(7, run.FailedCalls);
        Assert.Equal(106, run.Evaluations);
        Assert.True(run.Differences.Count == 0, $"{run.Differences.Count} differences in {run.Consultations} consultations and {run.Evaluations} evaluations:\n{string.Join("\n", run.Differences.Take(20))}");
    }

    /// <summary>What a run over exported matches checked and found.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests assert the exact number of cases that were compared.</para>
    /// <para>When to use: Returned by <see cref="Run"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Consultations">How many consultation steps were evaluated.</param>
    /// <param name="FailedCalls">How many of them had a failed call.</param>
    /// <param name="Evaluations">How many evaluations of talk steps were compared.</param>
    /// <param name="Differences">The differences found.</param>
    internal sealed record EventsRun(int Consultations, int FailedCalls, int Evaluations, List<string> Differences, int InBattle = 0, int BattleTalks = 0);

    /// <summary>What a run over an export remembers from one step to the next.</summary>
    /// <remarks>
    /// <para>Purpose: The event rules read the facts of the last turn and the attack mix of the evaluation before, and a consultation of a talk match reads the decision that its talk step made.</para>
    /// <para>When to use: One for each exported match, made by <see cref="Run"/>.</para>
    /// <para>Expected outcome: A mutable holder that only the run changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class EventsMemory
    {
        /// <summary>The facts row of the last turn step, or null before the first.</summary>
        /// <remarks>
        /// <para>Purpose: What the evaluation reads about the turn before.</para>
        /// <para>When to use: Read by every evaluation, written at each turn step.</para>
        /// <para>Expected outcome: The exported row.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public JsonElement? Facts { get; set; }

        /// <summary>The attack mix of each seat at its last evaluation.</summary>
        /// <remarks>
        /// <para>Purpose: The tables do not hold the mix, and the mix override compares it with the earlier one.</para>
        /// <para>When to use: Read before and written after each evaluation.</para>
        /// <para>Expected outcome: One mix for each evaluated seat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Dictionary<SeatId, AttackMix> Mixes { get; } = [];

        /// <summary>The decision of each seat at the last talk step.</summary>
        /// <remarks>
        /// <para>Purpose: A consultation of a talk match reads the decision that its talk step made.</para>
        /// <para>When to use: Written at each talk step, read at each consultation step.</para>
        /// <para>Expected outcome: One decision for each seat that the talk step evaluated.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Dictionary<SeatId, ConsultDecision> Evaluated { get; } = [];
    }

    /// <summary>Evaluates the events at every consultation step, and at every evaluation of a talk step.</summary>
    /// <remarks>
    /// <para>Purpose: One loop for both kinds of export. A consultation counts as asked when the reference marked it consulted or sent a request, because a failed call is exported as not consulted. With messages on the decision comes from <see cref="ConsultOpening"/>, which adds the unread messages.</para>
    /// <para>When to use: By the two tests that compare the events.</para>
    /// <para>Expected outcome: The counts and the differences. The attack mix of each seat is carried from one evaluation to the next, because the tables do not hold it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The names of the exported matches.</param>
    /// <param name="load">Reads one exported match.</param>
    /// <param name="messages">Whether the talk stage is on in these matches.</param>
    internal static EventsRun Run(IEnumerable<string> names, Func<string, ExportedAiMatch> load, bool messages, bool withBattles = false)
    {
        List<string> differences = [];
        int consultations = 0;
        int failedCalls = 0;
        int evaluations = 0;
        int inBattle = 0;
        int battleTalks = 0;
        foreach (string name in names)
        {
            ReplayMatch replay = ReplayMatch.Of(load(name), withBattles);
            var memory = new EventsMemory();
            foreach (ExportedAiStep step in replay.Match.Steps)
            {
                if (step.Kind == "turn")
                {
                    memory.Facts = step.Json.GetProperty("facts");
                }
                else if (step.Kind == "consult" && withBattles && step.Json.TryGetProperty("beat", out _))
                {
                    // A consultation inside a battle has no triggers to evaluate: the seat is asked at every beat, and BattleMatchConsultationTests replays it.
                    inBattle++;
                }
                else if (step.Kind == "consult")
                {
                    consultations++;
                    failedCalls += ConsultationReplayTests.FailedCall(step) ? 1 : 0;
                    CheckConsultation(replay, step, memory, messages, differences);
                }
                else if (step.Kind == "talk" && !step.Json.TryGetProperty("evaluations", out _))
                {
                    // A talk inside a battle evaluates no trigger, and BattleMatchPromptTests compares what it says.
                    battleTalks++;
                }
                else if (step.Kind == "talk")
                {
                    evaluations += CheckEvaluations(replay, step, memory, differences);
                }
            }
        }

        return new EventsRun(consultations, failedCalls, evaluations, differences, inBattle, battleTalks);
    }

    /// <summary>Evaluates the events of one exported consultation and compares the decision with the export.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the overrides, the subscriptions, whether the seat was consulted, and the combat and contacts tables after the evaluation.</para>
    /// <para>When to use: By <see cref="Run"/>, once for each consultation step.</para>
    /// <para>Expected outcome: Lines added to the differences. The seat's attack mix is stored for the next evaluation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The match.</param>
    /// <param name="step">The consultation step.</param>
    /// <param name="memory">What the run remembers between steps.</param>
    /// <param name="messages">Whether the talk stage is on.</param>
    /// <param name="differences">The list that receives the lines.</param>
    private static void CheckConsultation(ReplayMatch replay, ExportedAiStep step, EventsMemory memory, bool messages, List<string> differences)
    {
        (JsonElement? facts, Dictionary<SeatId, AttackMix> mixes, Dictionary<SeatId, ConsultDecision> evaluated) = (memory.Facts, memory.Mixes, memory.Evaluated);
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        int turn = step.Json.GetProperty("turn").GetInt32();
        MatchState state = replay.StateOf(step.Before);
        SeatId seat = state.Seats[Array.IndexOf(replay.Names, seatName)].Id;
        state = WithMix(state, seat, mixes);
        var settings = new ConsultSettings(
            [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)],
            step.Json.GetProperty("usePrecomputation").GetBoolean(),
            Messages: messages);
        string label = $"{replay.Name} turn {turn} {seatName}";

        // With messages on, the reference evaluates every seat once, in the talk step, and the consultation that follows reads that decision. The state of the consultation already holds its outcome, and the messages that were written since decide whether an unread one calls for a consultation.
        ConsultDecision decision;
        if (messages)
        {
            if (!evaluated.TryGetValue(seat, out ConsultDecision? stored))
            {
                differences.Add($"{label}: no talk evaluation came before the consultation");
                return;
            }

            decision = stored with { State = state };
        }
        else
        {
            TurnFacts? turnFacts = turn <= 1 || facts is null ? null : ExportedTurnFacts.Of(state, replay.Names, facts.Value);
            decision = ConsultOpening.Evaluate(replay.Map, state, seat, turnFacts, ConsultMode.Events, settings);
            mixes[seat] = decision.State.Seats.First(row => row.Id == seat).Memory.LastAttackMix!;
        }

        bool consulted = ConsultOpening.Begin(replay.Map, decision.State, seat, decision, settings).Decision.Consult;

        // A failed call is exported as not consulted, so a consultation that sent a request counts as asked.
        bool asked = step.Json.GetProperty("consulted").GetBoolean() || step.Json.GetProperty("exchanges").GetArrayLength() > 0;
        if (consulted != asked)
        {
            differences.Add($"{label}: the port consults {consulted}, the reference {asked}");
        }

        if (messages)
        {
            return;
        }

        // The earlier exports list the overrides and subscriptions on the consultation step, and the talk exports list them on the talk step, where CheckEvaluations compares them.
        MatchState after = step.Json.GetProperty("consulted").GetBoolean()
            ? decision.State.WithSeat(seat, own => own with { Memory = own.Memory with { CombatSinceConsultation = [] } })
            : decision.State;
        Compare(differences, label, "overrides", [.. decision.Overrides.Select(Of)], [.. step.Json.GetProperty("overrides").EnumerateArray().Select(row => Canonical(JsonNode.Parse(row.GetRawText())))]);
        Compare(differences, label, "subscriptions", [.. decision.Subscriptions.Select(Of)], [.. step.Json.GetProperty("subscriptions").EnumerateArray().Select(row => Canonical(JsonNode.Parse(row.GetRawText())))]);
        differences.AddRange(AiComparison.Differences(label, replay.Map, after, replay.Names, step.After, ["ai_combat"]));
    }

    /// <summary>Evaluates the events of every seat of a talk step and compares them with the exported evaluations.</summary>
    /// <remarks>
    /// <para>Purpose: A talk step lists the overrides and subscriptions that the reference found for each seat before it asked anyone to talk. They are checked like those of a consultation.</para>
    /// <para>When to use: By <see cref="Run"/>, once for each talk step.</para>
    /// <para>Expected outcome: The number of evaluations compared. Lines are added to the differences, and each seat's attack mix is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The match.</param>
    /// <param name="step">The talk step.</param>
    /// <param name="memory">What the run remembers between steps.</param>
    /// <param name="differences">The list that receives the lines.</param>
    private static int CheckEvaluations(ReplayMatch replay, ExportedAiStep step, EventsMemory memory, List<string> differences)
    {
        (JsonElement? facts, Dictionary<SeatId, AttackMix> mixes) = (memory.Facts, memory.Mixes);
        MatchState state = replay.StateOf(step.Before);
        int turn = state.TurnNumber;
        int compared = 0;
        foreach (JsonElement evaluation in step.Json.GetProperty("evaluations").EnumerateArray())
        {
            string seatName = evaluation.GetProperty("seat").GetString() ?? string.Empty;
            SeatId seat = state.Seats[Array.IndexOf(replay.Names, seatName)].Id;
            state = WithMix(state, seat, mixes);
            TurnFacts? turnFacts = turn <= 1 || facts is null ? null : ExportedTurnFacts.Of(state, replay.Names, facts.Value);
            ConsultDecision decision = ConsultEvents.Evaluate(replay.Map, state, seat, turnFacts, ConsultMode.Events, true);
            state = decision.State;
            memory.Evaluated[seat] = decision;
            mixes[seat] = state.Seats.First(row => row.Id == seat).Memory.LastAttackMix!;
            string label = $"{replay.Name} turn {turn} talk evaluation of {seatName}";
            Compare(differences, label, "overrides", [.. decision.Overrides.Select(Of)], [.. evaluation.GetProperty("overrides").EnumerateArray().Select(row => Canonical(JsonNode.Parse(row.GetRawText())))]);
            Compare(differences, label, "subscriptions", [.. decision.Subscriptions.Select(Of)], [.. evaluation.GetProperty("subscriptions").EnumerateArray().Select(row => Canonical(JsonNode.Parse(row.GetRawText())))]);
            compared++;
        }

        differences.AddRange(AiComparison.Differences($"{replay.Name} turn {turn} talk step", replay.Map, state, replay.Names, step.After, ["ai_combat", "contacts"]));
        return compared;
    }

    /// <summary>Gives a seat the attack mix it had at its last evaluation.</summary>
    /// <remarks>
    /// <para>Purpose: The exported tables do not hold the attack mix, and the mix override compares it with the earlier one.</para>
    /// <para>When to use: Before a seat's events are evaluated.</para>
    /// <para>Expected outcome: The state with the remembered mix on the seat, or the state itself when none was remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="mixes">The remembered mixes.</param>
    private static MatchState WithMix(MatchState state, SeatId seat, Dictionary<SeatId, AttackMix> mixes) =>
        mixes.TryGetValue(seat, out AttackMix? remembered) ? state.WithSeat(seat, own => own with { Memory = own.Memory with { LastAttackMix = remembered } }) : state;

    /// <summary>Adds a line to the differences when two lists of rows are not the same.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the first place where the port's rows and the exported rows part, so a failure points at a row.</para>
    /// <para>When to use: By the replay of the exported consultations, once for the overrides and once for the subscriptions.</para>
    /// <para>Expected outcome: Nothing when the lists are equal under ordinal comparison. Otherwise one line with the label, the first position that differs and the two rows there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list that receives the line.</param>
    /// <param name="label">Names the match, the turn and the seat.</param>
    /// <param name="what">Names the kind of row.</param>
    /// <param name="got">The rows of the port.</param>
    /// <param name="wanted">The exported rows.</param>
    internal static void Compare(List<string> differences, string label, string what, string[] got, string[] wanted)
    {
        if (!got.SequenceEqual(wanted, StringComparer.Ordinal))
        {
            int at = 0;
            while (at < got.Length && at < wanted.Length && got[at] == wanted[at])
            {
                at++;
            }

            differences.Add($"{label}: {what} differ at {at} of {wanted.Length}/{got.Length}: wanted [{(at < wanted.Length ? wanted[at] : "-")}] got [{(at < got.Length ? got[at] : "-")}]");
        }
    }

    /// <summary>Starts the Europe match at a chosen turn with a chosen turn of the last consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The event rules depend on the turn number and on how long ago the seat was consulted.</para>
    /// <para>When to use: By the tests that build their own facts.</para>
    /// <para>Expected outcome: The map, the state of the opening with that turn number, and the first seat, whose memory holds that last consultation turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn number to set.</param>
    /// <param name="lastConsulted">The turn of the seat's last consultation.</param>
    private static (GameMap Map, MatchState State, SeatId Seat) Opened(int turn, int lastConsulted)
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        MatchState state = start with { TurnNumber = turn };
        state = state.WithSeat(seat, own => own with { Memory = own.Memory with { LastConsultationTurn = lastConsulted } });
        return (map, state, seat);
    }

    /// <summary>Builds the facts of a turn in which nobody fought, nothing was removed and nothing was destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test change one fact at a time with a <c>with</c> expression.</para>
    /// <para>When to use: By the tests that call the event evaluation directly.</para>
    /// <para>Expected outcome: Facts with empty tables of combatants and removed units, and with the marched and observed flags set for the one seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state that gives the seats.</param>
    /// <param name="seat">The seat whose flags are set.</param>
    /// <param name="marched">Whether the seat marched.</param>
    /// <param name="observed">Whether the seat saw an enemy act.</param>
    private static TurnFacts Quiet(MatchState state, SeatId seat, bool marched, bool observed) => new(
        state.Seats.ToImmutableDictionary(row => row.Id, _ => ImmutableArray<UnitId>.Empty),
        [],
        state.Seats.ToImmutableDictionary(row => row.Id, _ => ImmutableArray<UnitId>.Empty),
        [],
        ImmutableDictionary<SeatId, bool>.Empty.Add(seat, marched),
        ImmutableDictionary<SeatId, bool>.Empty.Add(seat, observed));

    /// <summary>Gives every unit of a seat a standing order to defend where it stands.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose units all hold orders is not idle, so the idle gate stays shut unless a test opens it.</para>
    /// <para>When to use: By the tests, before they evaluate the events of the seat.</para>
    /// <para>Expected outcome: The state with one Defend order added for each unit of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to change.</param>
    /// <param name="seat">The seat whose units get orders.</param>
    private static MatchState Ordered(MatchState state, SeatId seat) => state with
    {
        StandingOrders = state.StandingOrders.AddRange(state.Units.Where(unit => unit.Owner == Owner.Of(seat)).Select(unit => new KeyValuePair<UnitId, StandingOrder>(unit.Id, new StandingOrder
        {
            Unit = unit.Id,
            Owner = unit.Owner,
            Type = StandingOrderType.Defend,
            Status = StandingOrderStatus.Holding,
            Origin = unit.Cell,
            CreatedTurn = 1,
            Target = unit.Cell,
            TargetUnit = null,
            MaxDistance = null,
            AvoidsEnemies = false,
            Waypoints = [],
            WaypointIndex = 0,
            TurnEnds = [],
            TurnsRemaining = 0,
            NextMove = null,
        }))),
    };

    /// <summary>A seat that marched, holds orders and saw no enemy act is not consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that quiet turns cost no model call.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The decision does not consult and holds no overrides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatActedWithOrdersAndNoEnemyInSightIsNotConsulted()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat);

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, true, false), ConsultMode.Events, true);

        Assert.False(decision.Consult);
        Assert.Empty(decision.Overrides);
    }

    /// <summary>A seat that did not march is consulted without any event.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the idle gate: a seat that did nothing gets a consultation by the policy alone.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The decision consults and is marked as by the policy only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIdleSeatIsConsultedByThePolicyAlone()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat);

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, false, false), ConsultMode.Events, true);

        Assert.True(decision.Consult);
        Assert.True(decision.PolicyOnly);
    }

    /// <summary>A seat that saw an enemy act is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that an observed enemy move calls for a consultation even when the seat itself marched.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The decision consults and is marked as by the policy only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnemyThatActedInSightCallsForAConsultation()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat);

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, true, true), ConsultMode.Events, true);

        Assert.True(decision.Consult);
        Assert.True(decision.PolicyOnly);
    }

    /// <summary>The dead man's override fires when five turns have passed since the last consultation, and not at four.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the limit after which a silent seat is consulted anyway.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No dead man override after four turns. After five there is exactly one, with five turns since.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDeadManFiresAfterFiveTurnsAndNotBefore()
    {
        (GameMap map, MatchState four, SeatId seat) = Opened(6, 2);
        four = Ordered(four, seat);
        (_, MatchState five, _) = Opened(7, 2);
        five = Ordered(five, seat);

        Assert.DoesNotContain(ConsultEvents.Evaluate(map, four, seat, Quiet(four, seat, true, false), ConsultMode.Events, true).Overrides, row => row.Type == "deadman");
        ConsultOverride fired = Assert.Single(ConsultEvents.Evaluate(map, five, seat, Quiet(five, seat, true, false), ConsultMode.Events, true).Overrides, row => row.Type == "deadman");
        Assert.Equal(5, fired.TurnsSince);
    }

    /// <summary>In every-turn mode the seat is consulted and no event is evaluated.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that this mode skips the rules and leaves the memory as it was, including the new contacts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The decision consults with no overrides, the state is unchanged and the one new contact is still in the memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTurnModeConsultsWithoutEvaluatingAnyEvent()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = state.WithSeat(seat, own => own with { Memory = own.Memory with { NewContacts = [state.Units.First(unit => unit.Owner != Owner.Of(seat)).Id] } });

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, null, ConsultMode.EveryTurn, true);

        Assert.True(decision.Consult);
        Assert.Empty(decision.Overrides);
        Assert.Equal(state, decision.State);
        Assert.Single(decision.State.Seats.First(row => row.Id == seat).Memory.NewContacts);
    }

    /// <summary>An evaluation clears the new contacts and records the fighters even when no consultation follows.</summary>
    /// <remarks>
    /// <para>Purpose: The memory changes of an evaluation count whether or not the model is called.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A first combat override for the fighter, an empty list of new contacts and the fighter in the combat since the last consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEvaluationConsumesNewContactsAndAddsCombatEvenWhenNoConsultationFollows()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat);
        UnitId fighter = state.Units.First(unit => unit.Owner == Owner.Of(seat)).Id;
        UnitId contact = state.Units.First(unit => unit.Owner != Owner.Of(seat)).Id;
        state = state.WithSeat(seat, own => own with { Memory = own.Memory with { NewContacts = [contact] } });
        Assert.Single(state.Seats.First(row => row.Id == seat).Memory.NewContacts);
        TurnFacts facts = Quiet(state, seat, true, false) with { Combatants = ImmutableDictionary<SeatId, ImmutableArray<UnitId>>.Empty.Add(seat, [fighter]) };

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, facts, ConsultMode.Events, true);

        Assert.Contains(decision.Overrides, row => row.Type == "first_combat" && row.Unit == fighter);
        CommanderMemory memory = decision.State.Seats.First(row => row.Id == seat).Memory;
        Assert.Empty(memory.NewContacts);
        Assert.Contains(fighter, memory.CombatSinceConsultation);
    }

    /// <summary>Of two seats with orders, only the one that did not march is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the idle gate looks at each seat's own marching and not at the match.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The seat that marched is not consulted. The other seat is, by the policy alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheSeatThatActedLeavesTheIdleGate()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        SeatId other = state.Seats[1].Id;
        state = Ordered(Ordered(state, seat), other);
        state = state.WithSeat(other, own => own with { Memory = own.Memory with { LastConsultationTurn = 2 } });
        TurnFacts facts = Quiet(state, seat, true, false) with { Marched = ImmutableDictionary<SeatId, bool>.Empty.Add(seat, true).Add(other, false) };

        Assert.False(ConsultEvents.Evaluate(map, state, seat, facts, ConsultMode.Events, true).Consult);
        ConsultDecision second = ConsultEvents.Evaluate(map, state, other, facts, ConsultMode.Events, true);
        Assert.True(second.Consult);
        Assert.True(second.PolicyOnly);
    }

    /// <summary>An operation event of this turn fires an operation update only when orders are enabled.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the operation update is tied to the orders tools.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The operation update override is present with orders on and absent with orders off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOperationEventOfThisTurnCallsForAConsultationOnlyWithOrdersOn()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat).WithSeat(seat, own => own with { Memory = own.Memory with { OperationEventTurn = 3 } });
        TurnFacts quiet = Quiet(state, seat, true, false);

        Assert.Contains(ConsultEvents.Evaluate(map, state, seat, quiet, ConsultMode.Events, true).Overrides, row => row.Type == "operation_update");
        Assert.DoesNotContain(ConsultEvents.Evaluate(map, state, seat, quiet, ConsultMode.Events, false).Overrides, row => row.Type == "operation_update");
    }

    /// <summary>A subscription for two turns fires once two turns have passed since it was stored.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the turns subscription that a model sets for itself.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Exactly one subscription fires, with the event turns and the stored parameter of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnsSubscriptionFiresWhenItsTurnsHavePassed()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(5, 4);
        state = Ordered(state, seat).WithSeat(seat, own => own with { Memory = own.Memory with { Callbacks = [new CallbackSubscription("turns", "{\"n\":2}", 3)] } });

        FiredSubscription fired = Assert.Single(ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, true, false), ConsultMode.Events, true).Subscriptions);

        Assert.Equal("turns", fired.Event);
        Assert.Equal(2, (int)fired.Parameters["n"]!);
    }

    /// <summary>Checks a turn count that is a fraction or too large.</summary>
    /// <remarks>
    /// <para>Purpose: The model writes the count. Converting it to a whole number made a huge one overflow and fire every turn, and made a fraction fire a turn early.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: It fires only when that many turns have passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count as the model wrote it.</param>
    /// <param name="fires">Whether it fires two turns after it was stored.</param>
    [Theory]
    [InlineData("1.5", true)]
    [InlineData("2.5", false)]
    [InlineData("2147483647", false)]
    [InlineData("1e20", false)]
    public void ATurnsSubscriptionComparesTheCountAsTheModelWroteIt(string count, bool fires)
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(5, 4);
        state = Ordered(state, seat).WithSeat(seat, own => own with { Memory = own.Memory with { Callbacks = [new CallbackSubscription("turns", $"{{\"n\":{count}}}", 3)] } });

        Assert.Equal(fires, !ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, true, false), ConsultMode.Events, true).Subscriptions.IsEmpty);
    }
}
