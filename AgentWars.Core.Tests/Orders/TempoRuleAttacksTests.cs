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

    private static MatchState Spares(MatchState state, params SeatId[] sides) =>
        state.WithSeat(OrderFixture.One, own => own with { Memory = own.Memory with { SparedSides = [.. sides.Select(side => new SparedSide(side, 1))] } });

    private static int Shots(OrderFixture fixture, MatchState state, MatchUnit shooter) =>
        TempoRuleAttacks.Collect(fixture.Map, state, OrderFixture.One, new HashSet<UnitId>()).Ranged.Count(row => row.Unit == shooter.Id);

    [Fact]
    public void AnIdleUnitWithALegalShotFires()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        TempoSweep sweep = TempoRuleAttacks.Collect(fixture.Map, fixture.State, OrderFixture.One, new HashSet<UnitId>());
        Assert.Equal(new RangedAttack(shooter.Id, target), Assert.Single(sweep.Ranged, row => row.Unit == shooter.Id));
    }

    [Fact]
    public void HoldFireStopsTheSweep()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        MatchState state = fixture.State with { StandingOrders = fixture.State.StandingOrders.SetItem(shooter.Id, NewUnitOrders.HoldFire(shooter.Id, shooter.Owner, shooter.Cell, 1)) };
        Assert.Equal(0, Shots(fixture, state, shooter));
    }

    [Fact]
    public void AUnitThatAlreadyAttacksGetsNoSecondShot()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        Assert.DoesNotContain(TempoRuleAttacks.Collect(fixture.Map, fixture.State, OrderFixture.One, new HashSet<UnitId> { shooter.Id }).Ranged, row => row.Unit == shooter.Id);
    }

    [Fact]
    public void InfantryHasNoRangedAttackToSweep()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged(UnitType.Infantry);
        Assert.Equal(0, Shots(fixture, fixture.State, shooter));
    }

    [Fact]
    public void ASeatThatSeesNoEnemyHasNothingToSweep()
    {
        OrderFixture start = OrderFixture.Start(false);
        (OrderFixture fixture, MatchUnit shooter) = start.WithOwn(start.Land(true), UnitType.Armor, 71);
        MatchState alone = fixture.State with { Units = [.. fixture.State.Units.Where(unit => unit.Owner.Seat != Enemy)] };
        Assert.Equal(0, Shots(fixture, alone, shooter));
    }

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

    [Fact]
    public void AStandingStrikeOfAUnitThatTheModelFerriesIsDropped()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        var standing = new OrderSet { AirStrikes = [new AirStrike(shooter.Id, shooter.Cell, StrikeTarget.Units)] };
        MergedAttacks merged = TempoRuleAttacks.Merge(fixture.Map, fixture.State, OrderFixture.One, standing, OrderSet.Empty, new HashSet<UnitId> { shooter.Id });
        Assert.DoesNotContain(merged.Strikes, row => row.Unit == shooter.Id);
        Assert.DoesNotContain(merged.Ranged, row => row.Unit == shooter.Id);
    }

    [Fact]
    public void TheSweepAndTheStandingOrdersGiveThePicksThatThePlanStores()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        MergedAttacks merged = TempoRuleAttacks.Merge(fixture.Map, fixture.State, OrderFixture.One, OrderSet.Empty, OrderSet.Empty, new HashSet<UnitId>());
        Assert.Equal(new PlannedAttack(shooter.Id, target), Assert.Single(merged.Picks, pick => pick.Unit == shooter.Id));
    }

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

    [Fact]
    public void TheSweepSkipsASparedSideAndAnEmptyListRestoresTheShot()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        Assert.Equal(0, Shots(fixture, Spares(fixture.State, Enemy), shooter));
        Assert.Equal(1, Shots(fixture, Spares(fixture.State), shooter));
    }

    [Fact]
    public void ARowOfTheModelAgainstASparedSideIsKept()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target) = Staged();
        MatchState spared = Spares(fixture.State, Enemy);
        Assert.DoesNotContain(TempoRuleAttacks.Merge(fixture.Map, spared, OrderFixture.One, OrderSet.Empty, OrderSet.Empty, new HashSet<UnitId>()).Ranged, row => row.Unit == shooter.Id);
        var ordered = new OrderSet { RangedAttacks = [new RangedAttack(shooter.Id, target)] };
        Assert.Contains(TempoRuleAttacks.Merge(fixture.Map, spared, OrderFixture.One, OrderSet.Empty, ordered, new HashSet<UnitId>()).Ranged, row => row.Unit == shooter.Id && row.Target == target);
    }

    [Fact]
    public void ADefendingUnitDoesNotFireAtASparedSideUntilTheListIsEmpty()
    {
        (OrderFixture fixture, MatchUnit shooter, _) = Staged();
        MatchState defending = fixture.State with { StandingOrders = fixture.State.StandingOrders.SetItem(shooter.Id, NewUnitOrders.Defend(shooter.Id, shooter.Owner, shooter.Cell, 1)) };
        Assert.Empty(StandingOrderActions.Generate(fixture.Map, Spares(defending, Enemy), shooter.Owner).Orders.RangedAttacks);
        Assert.Single(StandingOrderActions.Generate(fixture.Map, Spares(defending), shooter.Owner).Orders.RangedAttacks);
    }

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
