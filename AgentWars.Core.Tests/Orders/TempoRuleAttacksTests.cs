using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the sweep that gives idle units their shot, and the sides a seat spares.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tempoRuleAttacks.test.ts</c> and <c>standingOrdersHoldAutomaticFireAgainst.test.ts</c>: an idle unit with a legal shot fires, hold fire and an earlier attack stop the sweep, the model's row beats a standing order and the sweep, and a spared side is never picked by automatic fire but may still be ordered.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TempoRuleAttacksTests
{
    /// <summary>The seat that plays against seat 1 in the fixtures.</summary>
    /// <remarks>
    /// <para>Purpose: Names the enemy seat of <see cref="OrderFixture"/> once, so the tests can filter its units and spare it.</para>
    /// <para>When to use: In the tests that remove the enemy's units or put the enemy on the spared list.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Enemy = new(2);

    /// <summary>One armored unit of seat 1 with an enemy infantry on the hex next to it.</summary>
    private static (OrderFixture Fixture, MatchUnit Shooter, HexCell Target) Staged(UnitType shooterType = UnitType.Armor)
    {
        OrderFixture start = OrderFixture.Start(false);
        HexCell post = start.Land(true);
        (OrderFixture withShooter, MatchUnit shooter) = start.WithOwn(post, shooterType, 71);
        HexCell target = withShooter.Map.Hexes.Values
            .Where(hex => hex.Role == HexRole.MemberLand && HexRange.Distance(post, hex.Cell) == 1 && hex.Cell != start.Base)
            .Select(hex => hex.Cell)
            .Order()
            .First();
        return (withShooter.WithEnemy(target), shooter, target);
    }

    /// <summary>Gives seat 1 a memory that spares the named sides.</summary>
    /// <remarks>
    /// <para>Purpose: Sets up the spared-sides list that automatic fire must respect.</para>
    /// <para>When to use: Call it with sides to spare, or with none to get an empty list.</para>
    /// <para>Expected outcome: The state with one spared-side entry for each side in seat 1's memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match to change.</param>
    /// <param name="sides">The sides seat 1 spares.</param>
    private static MatchState Spares(MatchState state, params SeatId[] sides) =>
        state.WithSeat(OrderFixture.One, own => own with { Memory = own.Memory with { SparedSides = [.. sides.Select(side => new SparedSide(side, 1))] } });

    /// <summary>Counts the ranged rows the sweep gives one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Reduces a sweep to the one number that most tests compare.</para>
    /// <para>When to use: When a test asks whether the sweep makes the shooter fire, and how often.</para>
    /// <para>Expected outcome: The number of ranged rows of the shooter that the sweep collected for seat 1, with no unit claimed by the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture that holds the map.</param>
    /// <param name="state">The state to sweep.</param>
    /// <param name="shooter">The unit to count rows for.</param>
    private static int Shots(OrderFixture fixture, MatchState state, MatchUnit shooter) =>
        TempoRuleAttacks.Collect(fixture.Map, state, OrderFixture.One, new HashSet<UnitId>()).Ranged.Count(row => row.Unit == shooter.Id);

    /// <summary>An idle armored unit next to an enemy gets a ranged row for it.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the basic case of the sweep.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep holds exactly one ranged attack of the shooter, aimed at the enemy's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIdleUnitWithALegalShotFires()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        TempoSweep sweep = TempoRuleAttacks.Collect(fixture.Map, fixture.State, OrderFixture.One, new HashSet<UnitId>());
        Assert.Equal(new RangedAttack(shooter.Id, target), Assert.Single(sweep.Ranged, row => row.Unit == shooter.Id));
    }

    /// <summary>A hold fire standing order keeps the unit out of the sweep.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a unit told to hold fire is never given a shot.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With a hold fire order on the shooter the sweep gives it 0 rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HoldFireStopsTheSweep()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        MatchState state = fixture.State with { StandingOrders = fixture.State.StandingOrders.SetItem(shooter.Id, NewUnitOrders.HoldFire(shooter.Id, shooter.Owner, shooter.Cell, 1)) };
        Assert.Equal(0, Shots(fixture, state, shooter));
    }

    /// <summary>A unit the model already claimed gets no sweep row.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a unit fires at most once a turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With the shooter in the claimed set, the sweep holds no ranged row of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitThatAlreadyAttacksGetsNoSecondShot()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        Assert.DoesNotContain(TempoRuleAttacks.Collect(fixture.Map, fixture.State, OrderFixture.One, new HashSet<UnitId> { shooter.Id }).Ranged, row => row.Unit == shooter.Id);
    }

    /// <summary>An infantry unit next to an enemy gets no ranged row.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the sweep only picks unit types that have a ranged attack.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep gives the infantry unit 0 rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryHasNoRangedAttackToSweep()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged(UnitType.Infantry);
        Assert.Equal(0, Shots(fixture, fixture.State, shooter));
    }

    /// <summary>A seat with no enemy unit left gets no ranged row.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the sweep needs a target: the test removes every unit of the enemy seat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sweep gives the armored unit 0 rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatSeesNoEnemyHasNothingToSweep()
    {
        OrderFixture start = OrderFixture.Start(false);
        (OrderFixture fixture, MatchUnit shooter) = start.WithOwn(start.Land(true), UnitType.Armor, 71);
        MatchState alone = fixture.State with { Units = [.. fixture.State.Units.Where(unit => unit.Owner.Seat != Enemy)] };
        Assert.Equal(0, Shots(fixture, alone, shooter));
    }

    /// <summary>When the model, a standing order and the sweep all want the unit, the model's ranged row wins.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the order of precedence in the merge, and that the unit's standing air strike is dropped once the model fires it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The merged rows hold the model's ranged attack once for the shooter and no strike of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheModelsRowOutranksAStandingOrderAndTheSweep()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        var standing = new OrderSet
        {
            RangedAttacks = [new RangedAttack(shooter.Id, shooter.Cell)],
            AirStrikes = [new AirStrike(shooter.Id, shooter.Cell, StrikeTarget.Units)],
        };
        var model = new OrderSet { RangedAttacks = [new RangedAttack(shooter.Id, target)] };
        MergedAttacks merged = TempoRuleAttacks.Merge(fixture.Map, fixture.State, OrderFixture.One, standing, model, new HashSet<UnitId>());
        Assert.Equal(new RangedAttack(shooter.Id, target), Assert.Single(merged.Ranged, row => row.Unit == shooter.Id));
        Assert.DoesNotContain(merged.Strikes, row => row.Unit == shooter.Id);
    }

    /// <summary>A unit the model ferries gets neither its standing strike nor a sweep shot.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a ferrying unit cannot also attack in the same turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With the shooter in the claimed set, the merged rows hold no strike and no ranged row of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandingStrikeOfAUnitThatTheModelFerriesIsDropped()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        var standing = new OrderSet { AirStrikes = [new AirStrike(shooter.Id, shooter.Cell, StrikeTarget.Units)] };
        MergedAttacks merged = TempoRuleAttacks.Merge(fixture.Map, fixture.State, OrderFixture.One, standing, OrderSet.Empty, new HashSet<UnitId> { shooter.Id });
        Assert.DoesNotContain(merged.Strikes, row => row.Unit == shooter.Id);
        Assert.DoesNotContain(merged.Ranged, row => row.Unit == shooter.Id);
    }

    /// <summary>The merge turns the sweep's shot into a planned attack pick.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the picks that the turn plan stores for the unit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With no orders at all, the picks hold one planned attack of the shooter at the enemy's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSweepAndTheStandingOrdersGiveThePicksThatThePlanStores()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        MergedAttacks merged = TempoRuleAttacks.Merge(fixture.Map, fixture.State, OrderFixture.One, OrderSet.Empty, OrderSet.Empty, new HashSet<UnitId>());
        Assert.Equal(new PlannedAttack(shooter.Id, target), Assert.Single(merged.Picks, pick => pick.Unit == shooter.Id));
    }

    /// <summary>A shot that a pursuit standing order gives is not stored as a pick.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a unit in pursuit shoots, but the plan does not list it as a chosen attack.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ranged rows contain the shooter and the picks do not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePicksLeaveOutAPursuitsShot()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        StandingOrder pursuit = NewUnitOrders.Defend(shooter.Id, shooter.Owner, shooter.Cell, 1) with { Type = StandingOrderType.Pursue };
        MatchState state = fixture.State with { StandingOrders = fixture.State.StandingOrders.SetItem(shooter.Id, pursuit) };
        var standing = new OrderSet { RangedAttacks = [new RangedAttack(shooter.Id, target)] };
        MergedAttacks merged = TempoRuleAttacks.Merge(fixture.Map, state, OrderFixture.One, standing, OrderSet.Empty, new HashSet<UnitId>());
        Assert.Contains(merged.Ranged, row => row.Unit == shooter.Id);
        Assert.DoesNotContain(merged.Picks, pick => pick.Unit == shooter.Id);
    }

    /// <summary>The sweep leaves out an enemy on the spared list, and fires again once the list is empty.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the spared-sides rule for automatic fire.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0 shots with the enemy spared, and 1 shot with an empty spared list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSweepSkipsASparedSideAndAnEmptyListRestoresTheShot()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        Assert.Equal(0, Shots(fixture, Spares(fixture.State, Enemy), shooter));
        Assert.Equal(1, Shots(fixture, Spares(fixture.State), shooter));
    }

    /// <summary>A row the model orders against a spared side stays in the merge.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that sparing only stops automatic fire, and an explicit order can still shoot the side.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Without the order the merge holds no row of the shooter, and with the order it holds the row aimed at the enemy's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowOfTheModelAgainstASparedSideIsKept()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        MatchState spared = Spares(fixture.State, Enemy);
        Assert.DoesNotContain(TempoRuleAttacks.Merge(fixture.Map, spared, OrderFixture.One, OrderSet.Empty, OrderSet.Empty, new HashSet<UnitId>()).Ranged, row => row.Unit == shooter.Id);
        var ordered = new OrderSet { RangedAttacks = [new RangedAttack(shooter.Id, target)] };
        Assert.Contains(TempoRuleAttacks.Merge(fixture.Map, spared, OrderFixture.One, OrderSet.Empty, ordered, new HashSet<UnitId>()).Ranged, row => row.Unit == shooter.Id && row.Target == target);
    }

    /// <summary>A unit on a defend order does not fire at a spared side, and does when nobody is spared.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the spared-sides rule in the standing order generator.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The generated orders hold no ranged attack with the enemy spared, and one with an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefendingUnitDoesNotFireAtASparedSideUntilTheListIsEmpty()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        MatchState defending = fixture.State with { StandingOrders = fixture.State.StandingOrders.SetItem(shooter.Id, NewUnitOrders.Defend(shooter.Id, shooter.Owner, shooter.Cell, 1)) };
        Assert.Empty(StandingOrderActions.Generate(fixture.Map, Spares(defending, Enemy), shooter.Owner).Orders.RangedAttacks);
        Assert.Single(StandingOrderActions.Generate(fixture.Map, Spares(defending), shooter.Owner).Orders.RangedAttacks);
    }

    /// <summary>A marching unit that engages en route holds fire at a spared side but keeps moving.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that sparing a side removes the shot and not the march.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With the enemy spared the generated orders have no ranged attack and still move the unit, and with an empty list they hold one ranged attack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchThatEngagesEnRouteDoesNotFireAtASparedSideAndStillMoves()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        var routes = new OrderRoutes(fixture.Map, fixture.State, shooter.Owner);
        HexCell destination = fixture.Map.Hexes.Values
            .Where(hex => hex.Role == HexRole.MemberLand && HexRange.Distance(shooter.Cell, hex.Cell) is > 1 and < 4 && routes.Plan(shooter, hex.Cell, false).Route is { Turns: > 0 })
            .Select(hex => hex.Cell)
            .Order()
            .First();
        StandingOrder march = NewUnitOrders.Defend(shooter.Id, shooter.Owner, shooter.Cell, 1) with { Type = StandingOrderType.March, Status = StandingOrderStatus.EnRoute, Target = destination, EngagesEnRoute = true };
        MatchState marching = fixture.State with { StandingOrders = fixture.State.StandingOrders.SetItem(shooter.Id, march) };
        GeneratedOrders held = StandingOrderActions.Generate(fixture.Map, Spares(marching, Enemy), shooter.Owner);
        Assert.Empty(held.Orders.RangedAttacks);
        Assert.Contains(held.Orders.Moves, row => row.Unit == shooter.Id);
        Assert.Single(StandingOrderActions.Generate(fixture.Map, Spares(marching), shooter.Owner).Orders.RangedAttacks);
    }
}
