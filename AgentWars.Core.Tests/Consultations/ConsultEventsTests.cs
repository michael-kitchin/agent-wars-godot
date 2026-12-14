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

    /// <summary>Builds the facts of the previous turn from the facts row of an exported turn step.</summary>
    /// <remarks>
    /// <para>Purpose: The event rules read what happened last turn (who fought, what was removed or destroyed, who marched). The export names seats by the reference's names and keeps the ids as text.</para>
    /// <para>When to use: Once for each exported consultation after the first turn.</para>
    /// <para>Expected outcome: Turn facts with the seat names mapped to seat ids by their position in the names. The table of seats that observed an enemy is left empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state that gives the seat ids.</param>
    /// <param name="names">The reference's seat names in the order of the seats.</param>
    /// <param name="facts">The exported facts row.</param>
    private static TurnFacts FactsOf(MatchState state, string[] names, JsonElement facts)
    {
        ImmutableDictionary<SeatId, ImmutableArray<UnitId>> Table(string property) => facts.GetProperty(property).EnumerateObject()
            .ToImmutableDictionary(row => state.Seats[Array.IndexOf(names, row.Name)].Id, row => row.Value.EnumerateArray().Select(id => UnitId.TryParse(id.GetString() ?? string.Empty)!.Value).ToImmutableArray());
        return new TurnFacts(
            Table("combatants"),
            [.. facts.GetProperty("removed").EnumerateArray().Select(id => UnitId.TryParse(id.GetString() ?? string.Empty)!.Value)],
            Table("removedBySeat"),
            [.. facts.GetProperty("destroyed").EnumerateArray().Select(row => new AgentWars.Core.Losses.InfrastructureEvent(AiStates.Cell(row, "h3Index"), RecordedOrderSets.TargetOf(AiStates.Text(row, "targetType")), row.GetProperty("changedRubbleCount").GetInt32(), row.GetProperty("destroyedAirUnitsCount").GetInt32()))],
            facts.GetProperty("marched").EnumerateObject().ToImmutableDictionary(row => state.Seats[Array.IndexOf(names, row.Name)].Id, row => row.Value.GetBoolean()),
            ImmutableDictionary<SeatId, bool>.Empty);
    }

    /// <summary>Evaluates the consultation events for every exported consultation and compares them with the export.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the event rules of the reference: which overrides and subscriptions fire, in what order, and what the evaluation changes in the seat's memory.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: More than 100 consultations are checked, and none differs in its overrides, its subscriptions or its tables after the evaluation (the combat memory included).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedConsultationFiresTheSameEventsInTheSameOrder()
    {
        List<string> differences = [];
        int checkedCount = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            JsonElement? lastFacts = null;
            JsonElement? factsBefore = null;
            ExportedAiStep? lastTurn = null;
            Dictionary<SeatId, AttackMix> mixes = [];
            foreach (ExportedAiStep step in match.Steps)
            {
                if (step.Kind == "turn")
                {
                    lastFacts = step.Json.GetProperty("facts");
                    lastTurn = step;
                    continue;
                }

                if (step.Kind != "consult")
                {
                    continue;
                }

                factsBefore = lastFacts;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                int turn = step.Json.GetProperty("turn").GetInt32();
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                if (mixes.TryGetValue(seat, out AttackMix? remembered))
                {
                    state = state.WithSeat(seat, own => own with { Memory = own.Memory with { LastAttackMix = remembered } });
                }

                TurnFacts? facts = turn <= 1 || factsBefore is null ? null : FactsOf(state, names, factsBefore.Value);
                bool ordersEnabled = Tools(step).OrdersEnabled;
                ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, facts, ConsultMode.Events, ordersEnabled);
                checkedCount++;
                mixes[seat] = decision.State.Seats.First(row => row.Id == seat).Memory.LastAttackMix!;
                MatchState after = step.Json.GetProperty("consulted").GetBoolean()
                    ? decision.State.WithSeat(seat, own => own with { Memory = own.Memory with { CombatSinceConsultation = [] } })
                    : decision.State;
                string label = $"{name} turn {turn} {seatName}";
                string[] wantedOverrides = [.. step.Json.GetProperty("overrides").EnumerateArray().Select(row => Canonical(JsonNode.Parse(row.GetRawText())))];
                string[] wantedSubscriptions = [.. step.Json.GetProperty("subscriptions").EnumerateArray().Select(row => Canonical(JsonNode.Parse(row.GetRawText())))];
                Compare(differences, label, "overrides", [.. decision.Overrides.Select(Of)], wantedOverrides);
                Compare(differences, label, "subscriptions", [.. decision.Subscriptions.Select(Of)], wantedSubscriptions);
                differences.AddRange(AiComparison.Differences(label, map, after, names, step.After, ["ai_combat"]));
            }

            _ = lastTurn;
        }

        Assert.True(checkedCount > 100);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {checkedCount} consultations:\n{string.Join("\n", differences.Take(20))}");
    }

    /// <summary>Reads the tool flags that an exported consultation had.</summary>
    /// <remarks>
    /// <para>Purpose: Whether orders were enabled decides which events can fire, and the export lists only tool groups.</para>
    /// <para>When to use: By the replay of the exported consultations.</para>
    /// <para>Expected outcome: The flags of the tools that the step's groups name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported consultation step.</param>
    private static AgentWars.Core.CommanderTools.ToolFlags Tools(ExportedAiStep step) => AgentWars.Core.CommanderTools.ToolGroups.FlagsFor(AgentWars.Core.CommanderTools.ToolGroups.NamesForGroups(step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)));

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
    private static void Compare(List<string> differences, string label, string what, string[] got, string[] wanted)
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
