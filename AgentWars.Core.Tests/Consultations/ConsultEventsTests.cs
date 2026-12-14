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
    private static string Canonical(JsonNode? node) => node switch
    {
        JsonObject record => "{" + string.Join(",", record.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"\"{pair.Key}\":{Canonical(pair.Value)}")) + "}",
        JsonArray list => "[" + string.Join(",", list.Select(Canonical)) + "]",
        null => "null",
        _ => node.ToJsonString(),
    };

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

    private static string Of(FiredSubscription row)
    {
        JsonObject record = new() { ["event"] = row.Event, ["params"] = row.Parameters.DeepClone() };
        if (row.Unit is { } unit)
        {
            record["unitId"] = unit.ToString();
        }

        return Canonical(record);
    }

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

    private static AgentWars.Core.CommanderTools.ToolFlags Tools(ExportedAiStep step) => AgentWars.Core.CommanderTools.ToolGroups.FlagsFor(AgentWars.Core.CommanderTools.ToolGroups.NamesForGroups(step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)));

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

    private static (GameMap Map, MatchState State, SeatId Seat) Opened(int turn, int lastConsulted)
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        MatchState state = start with { TurnNumber = turn };
        state = state.WithSeat(seat, own => own with { Memory = own.Memory with { LastConsultationTurn = lastConsulted } });
        return (map, state, seat);
    }

    private static TurnFacts Quiet(MatchState state, SeatId seat, bool marched, bool observed) => new(
        state.Seats.ToImmutableDictionary(row => row.Id, _ => ImmutableArray<UnitId>.Empty),
        [],
        state.Seats.ToImmutableDictionary(row => row.Id, _ => ImmutableArray<UnitId>.Empty),
        [],
        ImmutableDictionary<SeatId, bool>.Empty.Add(seat, marched),
        ImmutableDictionary<SeatId, bool>.Empty.Add(seat, observed));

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

    [Fact]
    public void ASeatThatActedWithOrdersAndNoEnemyInSightIsNotConsulted()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat);

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, true, false), ConsultMode.Events, true);

        Assert.False(decision.Consult);
        Assert.Empty(decision.Overrides);
    }

    [Fact]
    public void AnIdleSeatIsConsultedByThePolicyAlone()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat);

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, false, false), ConsultMode.Events, true);

        Assert.True(decision.Consult);
        Assert.True(decision.PolicyOnly);
    }

    [Fact]
    public void AnEnemyThatActedInSightCallsForAConsultation()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat);

        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, true, true), ConsultMode.Events, true);

        Assert.True(decision.Consult);
        Assert.True(decision.PolicyOnly);
    }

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

    [Fact]
    public void AnOperationEventOfThisTurnCallsForAConsultationOnlyWithOrdersOn()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(3, 2);
        state = Ordered(state, seat).WithSeat(seat, own => own with { Memory = own.Memory with { OperationEventTurn = 3 } });
        TurnFacts quiet = Quiet(state, seat, true, false);

        Assert.Contains(ConsultEvents.Evaluate(map, state, seat, quiet, ConsultMode.Events, true).Overrides, row => row.Type == "operation_update");
        Assert.DoesNotContain(ConsultEvents.Evaluate(map, state, seat, quiet, ConsultMode.Events, false).Overrides, row => row.Type == "operation_update");
    }

    [Fact]
    public void ATurnsSubscriptionFiresWhenItsTurnsHavePassed()
    {
        (GameMap map, MatchState state, SeatId seat) = Opened(5, 4);
        state = Ordered(state, seat).WithSeat(seat, own => own with { Memory = own.Memory with { Callbacks = [new CallbackSubscription("turns", "{\"n\":2}", 3)] } });

        FiredSubscription fired = Assert.Single(ConsultEvents.Evaluate(map, state, seat, Quiet(state, seat, true, false), ConsultMode.Events, true).Subscriptions);

        Assert.Equal("turns", fired.Event);
        Assert.Equal(2, (int)fired.Parameters["n"]!);
    }
}
