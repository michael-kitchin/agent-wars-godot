using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the sweep that sends idle air units toward the fight.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tempoRuleAirFerry.test.ts</c>: an idle squadron ferries to the friendly airport nearest to the enemy, a claimed or holding squadron or one that can already strike stays, a two-hop airport is found, and an airport with no chain is not ordered. It also covers the model's own ferries and their drop reasons.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TempoRuleFerriesTests
{
    /// <summary>Finds a hex at an exact distance from a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests positions at known ranges without naming cells from the map.</para>
    /// <para>When to use: When a test needs a hex a set number of steps from the base or from an airport.</para>
    /// <para>Expected outcome: The first hex in cell order, on the map and not in the skip list, at that distance.</para>
    /// </remarks>
    /// <param name="fixture">The fixture that holds the map.</param>
    /// <param name="from">The hex to measure from.</param>
    /// <param name="distance">The distance in hexes.</param>
    /// <param name="skip">Hexes the answer must not be.</param>
    /// <exception cref="InvalidOperationException">No hex of the map lies at that distance outside the skip list.</exception>
    private static HexCell At(OrderFixture fixture, HexCell from, int distance, params HexCell[] skip) =>
        HexGrid.Disk(from, distance).Where(cell => HexLines.Distance(from, cell) == distance && fixture.Map.Hexes.ContainsKey(cell) && !skip.Contains(cell)).Order().First();

    /// <summary>Starts the order fixture with the air squadron as the only unit.</summary>
    /// <remarks>
    /// <para>Purpose: Removes every other unit, so the ferry sweep sees one squadron and no enemy until a test adds one.</para>
    /// <para>When to use: At the start of the tests that stage their own airports and enemies.</para>
    /// <para>Expected outcome: The fixture whose state holds only the fixture's air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static OrderFixture Alone()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        return fixture with { State = fixture.State with { Units = [fixture.Air] } };
    }

    /// <summary>Makes the named hexes airports of seat 1, next to the home airport.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the chain of friendly airports that a ferry may use.</para>
    /// <para>When to use: After the enemy is placed, to say where the squadron may land.</para>
    /// <para>Expected outcome: The state with an airport on the base and an airport that seat 1 controls on each named hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture to take the state from.</param>
    /// <param name="airports">The hexes to turn into airports.</param>
    private static MatchState Airports(OrderFixture fixture, params HexCell[] airports)
    {
        MatchState state = fixture.State with { Infrastructure = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty.Add(fixture.Base, new HexInfrastructure(0, 1, 0)) };
        foreach (HexCell cell in airports)
        {
            state = state with { Control = state.Control.SetItem(cell, Owner.Of(OrderFixture.One)), Infrastructure = state.Infrastructure.SetItem(cell, new HexInfrastructure(0, 1, 0)) };
        }

        return state;
    }

    /// <summary>Stages a squadron, a forward airport four hexes out and an enemy one hex past it.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the setup of the ferry tests: one airport is closer to the enemy than the base.</para>
    /// <para>When to use: In the tests that expect the squadron to move up.</para>
    /// <para>Expected outcome: The fixture with the enemy added, the forward airport, and the state in which that airport belongs to seat 1.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">No hex of the map fits the distances.</exception>
    private static (OrderFixture Fixture, HexCell Forward, MatchState State) Forward()
    {
        OrderFixture fixture = Alone();
        HexCell forward = At(fixture, fixture.Base, 4);
        HexCell enemy = HexGrid.Disk(forward, 1).Where(cell => fixture.Map.Hexes.ContainsKey(cell) && HexLines.Distance(fixture.Base, cell) == 5).Order().First();
        OrderFixture withEnemy = fixture.WithEnemy(enemy);
        return (withEnemy, forward, Airports(withEnemy, forward));
    }

    /// <summary>Runs the ferry sweep for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the argument list of the sweep.</para>
    /// <para>When to use: When a test asks what ferries the sweep gives.</para>
    /// <para>Expected outcome: The ferry orders the sweep collects, with the unavailable units left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture that holds the map.</param>
    /// <param name="state">The state to sweep.</param>
    /// <param name="unavailable">Units that already strike or ferry.</param>
    private static ImmutableArray<FerryOrder> Sweep(OrderFixture fixture, MatchState state, params UnitId[] unavailable) =>
        TempoRuleFerries.Collect(fixture.Map, state, OrderFixture.One, unavailable.ToHashSet());

    /// <summary>An idle squadron is ordered to the airport nearest to the enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the basic case of the ferry sweep.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep holds exactly one order, for the squadron to the forward airport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIdleSquadronFerriesForwardToTheCloserAirport()
    {
        (OrderFixture fixture, HexCell forward, MatchState state) = Forward();
        Assert.Equal(new FerryOrder(fixture.Air.Id, forward), Assert.Single(Sweep(fixture, state)));
    }

    /// <summary>A squadron marked unavailable gets no sweep ferry.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a unit that already strikes or ferries is not given a second order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASquadronThatStrikesOrFerriesAlreadyGetsNoSecondOrder()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        Assert.Empty(Sweep(fixture, state, fixture.Air.Id));
    }

    /// <summary>A hold fire standing order keeps the squadron out of the ferry sweep.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a squadron told to hold fire is not moved.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HoldFireStopsTheFerrySweep()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        state = state with { StandingOrders = state.StandingOrders.SetItem(fixture.Air.Id, NewUnitOrders.HoldFire(fixture.Air.Id, fixture.Air.Owner, fixture.Air.Cell, 1)) };
        Assert.Empty(Sweep(fixture, state));
    }

    /// <summary>A squadron that already has an enemy in strike range is not ferried.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the sweep moves only squadrons that cannot strike where they are.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With an enemy placed next to the base, the sweep is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASquadronWithAnEnemyInStrikeRangeStaysWhereItIs()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        HexCell near = At(fixture, fixture.Base, 1);
        OrderFixture closer = (fixture with { State = state }).WithEnemy(near);
        Assert.Empty(Sweep(closer, closer.State));
    }

    /// <summary>The sweep gives nothing when there is no enemy to fly toward or no airport to land on.</summary>
    /// <remarks>
    /// <para>Purpose: Guards both empty cases of the sweep.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep is empty after the enemy units are removed, and empty again after the control map is cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithoutAnEnemyOrWithoutAnAirportOrdersNothing()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        Assert.Empty(Sweep(fixture, state with { Units = [.. state.Units.Where(unit => unit.Owner.Seat != new SeatId(2))] }));
        Assert.Empty(Sweep(fixture, state with { Control = state.Control.Clear() }));
    }

    /// <summary>An airport two hops away is a destination, and it stops being one when the middle airport is lost.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the sweep follows chains of airports within flight range, and only chains.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep holds an order to the far airport with the middle one in place, and none once the middle airport has no infrastructure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATwoHopAirportIsOrderedAndAnAirportWithNoChainIsNot()
    {
        OrderFixture fixture = Alone();
        HexCell far = At(fixture, fixture.Base, 8);
        HexCell middle = HexLines.StraightPath(fixture.Base, far) is { } path ? path[4] : throw new InvalidOperationException("No straight path.");
        OrderFixture withEnemy = fixture.WithEnemy(HexGrid.Disk(far, 1).Where(cell => fixture.Map.Hexes.ContainsKey(cell) && HexLines.Distance(fixture.Base, cell) > 8).Order().First());
        MatchState state = Airports(withEnemy, middle, far);
        Assert.Contains(Sweep(withEnemy, state), order => order.Destination == far);
        MatchState broken = state with { Infrastructure = state.Infrastructure.SetItem(middle, default) };
        Assert.DoesNotContain(Sweep(withEnemy, broken), order => order.Destination == far);
    }

    /// <summary>A model's ferry to the hex the squadron is already on, or of a unit that strikes, is dropped with a reason.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the filtering of the model's own ferry rows and the text of the reasons it reports.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The good ferry stays and the broken one gives the already based reason, and a ferry of a striking unit is dropped with the cannot strike and ferry reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelsFerryThatCannotBeFlownOrWhoseUnitStrikesIsDroppedWithAReason()
    {
        (OrderFixture fixture, HexCell forward, MatchState state) = Forward();
        FerryOrder good = new(fixture.Air.Id, forward);
        FerryOrder broken = new(fixture.Air.Id, fixture.Base);
        (ImmutableArray<FerryOrder> ferries, ImmutableArray<string> reasons) = TempoRuleFerries.Build(fixture.Map, state, OrderFixture.One, [broken, good], new HashSet<UnitId>(), new HashSet<UnitId>(), unit => $"[{unit}]");
        Assert.Equal([good], ferries);
        Assert.Equal([$"Ferry [{fixture.Air.Id}]: {FerryRoutes.AlreadyBased}"], reasons);
        (ImmutableArray<FerryOrder> striking, ImmutableArray<string> struck) = TempoRuleFerries.Build(fixture.Map, state, OrderFixture.One, [good], new HashSet<UnitId> { fixture.Air.Id }, new HashSet<UnitId>(), unit => $"[{unit}]");
        Assert.Empty(striking);
        Assert.Equal([$"Air unit [{fixture.Air.Id}] cannot strike and ferry in the same turn"], struck);
    }

    /// <summary>A squadron that the model ferries keeps that one ferry and gets no second.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the sweep does not add an order for a unit that already has one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The result holds a single ferry order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSweepAfterAModelsFerryLeavesTheSquadronAlone()
    {
        (OrderFixture fixture, HexCell forward, MatchState state) = Forward();
        (ImmutableArray<FerryOrder> ferries, _) = TempoRuleFerries.Build(fixture.Map, state, OrderFixture.One, [new FerryOrder(fixture.Air.Id, forward)], new HashSet<UnitId>(), new HashSet<UnitId>(), unit => unit.ToString());
        Assert.Single(ferries);
    }
}
