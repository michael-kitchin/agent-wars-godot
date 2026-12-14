using System.Text.Json;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Operations;
using AgentWars.Core.Units;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Gathers the orders of the exported commander matches.</summary>
/// <remarks>
/// <para>Purpose: Shows that the port ends each gather step with the reference's orders, row for row and in order, and with the reference's standing orders, from the plan that the turn's consultation stored or from none.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every gather step of the four matches matches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnOrdersTests
{
    /// <summary>Gathers every exported step.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the orders of each seat in order, and then the tables the gather changes.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedGatherEndsAsInTheReference()
    {
        List<string> differences = [];
        int gathers = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "gather"))
            {
                gathers++;
                differences.AddRange(Gather(map, start, names, match, step));
            }
        }

        Assert.True(gathers >= 30, $"{gathers} gathers");
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
    }

    /// <summary>A stored plan is used as it is, and a seat without one gets orders built from its standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: Guards both ways of gathering the orders of a seat.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: With a plan, the moves are exactly the plan's. Without one, the marching unit gets a move and its standing order now holds the next move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStoredPlanIsTakenAsItIsAndASeatWithoutOneBuildsItsOrders()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        (OrderFixture withOwn, MatchUnit mine) = fixture.WithOwn(fixture.Land(true), UnitType.Infantry, 71);
        var routes = new OrderRoutes(withOwn.Map, withOwn.State, mine.Owner);
        HexCell destination = withOwn.Map.Hexes.Values
            .Where(hex => hex.Role == HexRole.MemberLand && HexRange.Distance(mine.Cell, hex.Cell) is > 1 and < 4 && routes.Plan(mine, hex.Cell, false).Route is { Turns: > 0 })
            .Select(hex => hex.Cell)
            .Order()
            .First();
        var plan = new OrderSet { Moves = [new UnitMove(mine.Id, destination)] };
        (_, OrderSet stored) = TurnOrders.Gather(withOwn.Map, withOwn.State, OrderFixture.One, plan);
        Assert.Equal([new UnitMove(mine.Id, destination)], stored.Moves);
        StandingOrder march = NewUnitOrders.Defend(mine.Id, mine.Owner, mine.Cell, 1) with { Type = StandingOrderType.March, Status = StandingOrderStatus.EnRoute, Target = destination };
        MatchState marching = withOwn.State with { StandingOrders = withOwn.State.StandingOrders.SetItem(mine.Id, march) };
        (MatchState after, OrderSet built) = TurnOrders.Gather(withOwn.Map, marching, OrderFixture.One, null);
        Assert.Equal(mine.Id, Assert.Single(built.Moves).Unit);
        Assert.NotNull(after.StandingOrders[mine.Id].NextMove);
    }

    /// <summary>Orders in a stored plan for a unit that the seat does not own are dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that an old plan cannot command another seat's unit.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Only the move of the seat's own unit stays, and the ranged attack of the other unit is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OrdersForAUnitTheSeatNoLongerOwnsAreDropped()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        (OrderFixture withOwn, MatchUnit mine) = fixture.WithOwn(fixture.Land(true), UnitType.Infantry, 71);
        MatchUnit foreign = withOwn.State.Units.First(unit => unit.Owner.Seat != OrderFixture.One);
        HexCell destination = withOwn.Land(false);
        var plan = new OrderSet { Moves = [new UnitMove(mine.Id, destination), new UnitMove(foreign.Id, destination)], RangedAttacks = [new RangedAttack(foreign.Id, destination)] };
        (_, OrderSet kept) = TurnOrders.Gather(withOwn.Map, withOwn.State, OrderFixture.One, plan);
        Assert.Equal([mine.Id], kept.Moves.Select(row => row.Unit));
        Assert.Empty(kept.RangedAttacks);
    }

    /// <summary>A standing order that the seat holds for another seat's unit is deleted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that stale standing orders do not stay in the state.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The standing order is not in the state after the gather.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandingOrderOfAUnitTheSeatNoLongerOwnsIsDeleted()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        MatchUnit foreign = fixture.State.Units.First(unit => unit.Owner.Seat != OrderFixture.One);
        StandingOrder stale = NewUnitOrders.Defend(foreign.Id, Owner.Of(OrderFixture.One), foreign.Cell, 1);
        MatchState state = fixture.State with { StandingOrders = fixture.State.StandingOrders.SetItem(foreign.Id, stale) };
        (MatchState after, _) = TurnOrders.Gather(fixture.Map, state, OrderFixture.One, OrderSet.Empty);
        Assert.False(after.StandingOrders.ContainsKey(foreign.Id));
    }

    /// <summary>An air operation in transit turns its carrier's sweep strike into a drop.</summary>
    /// <remarks>
    /// <para>Purpose: Guards how the operation and the gather of orders work together for cargo that is in the air.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The tempo rule alone would collect a strike by the carrier, but the gathered orders hold an air drop by the carrier on the city and no air strike by it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirOperationInTransitReplacesItsCarriersSweepStrikeWithADrop()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        (fixture, MatchUnit cargo) = fixture.WithOwn(fixture.Base, UnitType.Infantry, 72);
        MatchUnit aboard = cargo with { Carrier = fixture.Air.Id };
        HexCell city = fixture.Land(false);
        fixture = fixture.WithEnemy(HexGrid.Disk(fixture.Base, 3).Where(cell => cell != fixture.Base && fixture.Map.Hexes.ContainsKey(cell) && HexLines.Distance(fixture.Base, cell) == 2).Order().First());
        var operation = new Operation
        {
            Id = "seat1-op1",
            Method = OperationMethod.Air,
            Objective = city,
            Muster = fixture.Base,
            Landing = fixture.Base,
            Units = [aboard.Id],
            Carriers = [fixture.Air.Id],
            Phase = OperationPhase.Transit,
            Source = OperationSource.Engine,
            LaunchedTurn = 1,
            PhaseTurn = 1,
        };
        MatchState state = fixture.State.WithSeat(OrderFixture.One, own => own with { Memory = own.Memory with { Operations = [operation] } });
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == aboard.Id ? aboard : unit)] };
        Assert.Contains(TempoRuleAttacks.Collect(fixture.Map, state, OrderFixture.One, new HashSet<UnitId>()).Strikes, strike => strike.Unit == fixture.Air.Id);
        (_, OrderSet orders) = TurnOrders.Gather(fixture.Map, state, OrderFixture.One, null);
        Assert.Contains(orders.AirDrops, drop => drop.Unit == fixture.Air.Id && drop.Target == city);
        Assert.DoesNotContain(orders.AirStrikes, strike => strike.Unit == fixture.Air.Id);
    }

    /// <summary>Gathers the seats of one step and lists what differs.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the answer of the seat's successful consultation of the turn as the plan, or none.</para>
    /// <para>When to use: By <see cref="EveryExportedGatherEndsAsInTheReference"/>.</para>
    /// <para>Expected outcome: The differences of rows and tables.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="match">The match.</param>
    /// <param name="step">The gather step.</param>
    private static List<string> Gather(GameMap map, MatchState start, string[] names, ExportedAiMatch match, ExportedAiStep step)
    {
        int turn = step.Json.GetProperty("turn").GetInt32();
        string label = $"{step.Match} gather {turn}";
        MatchState state = AiStates.Build(map, start, names, step.Before);
        List<string> differences = [];
        foreach (JsonElement row in step.Json.GetProperty("orders").EnumerateArray())
        {
            Owner owner = CombatStates.OwnerOf(state, names, row[0].GetString());
            SeatId seat = owner.Seat ?? throw new InvalidDataException("A gather names a seat.");
            (state, OrderSet orders) = TurnOrders.Gather(map, state, seat, AiOrderSets.StoredPlan(match, turn, row[0].GetString() ?? string.Empty));
            OrderSet wanted = AiOrderSets.SetOf(row[1]);
            Compare(differences, label, names[Array.IndexOf(names, row[0].GetString())], "moves", orders.Moves, wanted.Moves);
            Compare(differences, label, row[0].GetString() ?? string.Empty, "ranged", orders.RangedAttacks, wanted.RangedAttacks);
            Compare(differences, label, row[0].GetString() ?? string.Empty, "strikes", orders.AirStrikes, wanted.AirStrikes);
            Compare(differences, label, row[0].GetString() ?? string.Empty, "ferries", orders.Ferries, wanted.Ferries);
            Compare(differences, label, row[0].GetString() ?? string.Empty, "boardings", orders.Boardings, wanted.Boardings);
            Compare(differences, label, row[0].GetString() ?? string.Empty, "missiles", orders.MissileLaunches, wanted.MissileLaunches);
            Compare(differences, label, row[0].GetString() ?? string.Empty, "drops", orders.AirDrops, wanted.AirDrops);
        }

        differences.AddRange(AiComparison.Differences(label, map, state, names, step.After, AiComparison.LedTurnTables));
        return differences;
    }

    /// <summary>Notes a difference between two lists of rows.</summary>
    /// <remarks>
    /// <para>Purpose: The rows must be the same, in the same order.</para>
    /// <para>When to use: By <see cref="Gather"/>.</para>
    /// <para>Expected outcome: One line when the lists differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The kind of row.</typeparam>
    /// <param name="differences">Where to add the line.</param>
    /// <param name="label">The step.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="list">The list name.</param>
    /// <param name="got">The port's rows.</param>
    /// <param name="wanted">The reference's rows.</param>
    private static void Compare<T>(List<string> differences, string label, string seat, string list, IReadOnlyList<T> got, IReadOnlyList<T> wanted)
    {
        if (!got.SequenceEqual(wanted))
        {
            differences.Add($"{label} {seat} {list}: the port [{string.Join("; ", got.Take(40))}] the reference [{string.Join("; ", wanted.Take(40))}]");
        }
    }
}
