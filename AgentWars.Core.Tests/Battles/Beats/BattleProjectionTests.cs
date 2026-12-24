using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Marches of a battle beat as they are carried out: projections and cargo.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's movement apply, plan state and consultation parity tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleProjectionTests
{
    /// <summary>Gives the first cell of the ring around a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>firstRingCellDistinctFrom</c>.</para>
    /// <para>When to use: When a test needs a neighboring cell.</para>
    /// <para>Expected outcome: A neighbor that is not the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    private static HexCell Neighbor(HexCell cell) => HexGrid.Disk(cell, 1).First(candidate => candidate != cell);

    /// <summary>Builds the planner's question for a march of the first sub-unit of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test ask for a first stop with a budget.</para>
    /// <para>When to use: By the first stop tests.</para>
    /// <para>Expected outcome: A query for the infantry of the battle's first sub-unit's kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The start.</param>
    /// <param name="to">The goal.</param>
    /// <param name="budget">The movement points.</param>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    private static MarchQuery Query(HexCell from, HexCell to, int budget, BattleContext context)
    {
        SubUnit unit = context.Battle.SubUnits[0];
        return new MarchQuery { From = from, To = to, MoveType = unit.Type, Budget = budget, Set = MarchSet.ForMover(context.Battle, context.Cells, unit.Owner, from), Weather = MarchWeather.Of(context.Battle, context.FactsOf(unit).Tags), Bonus = null };
    }

    /// <summary>With march stop leaves the carrier only when embarked land moves to a new cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: embarked land that moves to a new cell leaves its carrier, and one that stays keeps it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithMarchStopLeavesTheCarrierOnlyWhenEmbarkedLandMovesToANewCell()
    {
        BattleWorld world = BattleWorld.Start();
        SubUnit embarked = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Core[0], BattleWorld.Id(UnitType.Naval, 1));

        SubUnit moved = BattleProjection.WithMarchStop(embarked, world.Core[1]);
        SubUnit stayed = BattleProjection.WithMarchStop(embarked, world.Core[0]);

        Assert.Equal(world.Core[1], moved.Cell);
        Assert.Null(moved.EmbarkedOn);
        Assert.Equal(world.Core[0], stayed.Cell);
        Assert.NotNull(stayed.EmbarkedOn);
    }

    /// <summary>Opposing march moves an opposing sub unit within range.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning for the opposing party's march.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposingMarchMovesAnOpposingSubUnitWithinRange()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell dest = Neighbor(center);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center));

        Battle next = BattleProjection.AfterOpposingMarches(context, new MarchPlanCache(), [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), dest)]);

        Assert.Equal(dest, next.SubUnits[0].Cell);
    }

    /// <summary>Opposing march debarks embarked land that marches on its own.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: embarked land of the opposing party that is ordered to march leaves its ship.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposingMarchDebarksEmbarkedLandThatMarchesOnItsOwn()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell dest = Neighbor(center);
        SubUnitId ship = BattleWorld.Id(UnitType.Naval, 2);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Naval, 2, center), BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, center, ship));

        Battle next = BattleProjection.AfterOpposingMarches(context, new MarchPlanCache(), [new BeatMove(BattleWorld.Id(UnitType.Infantry, 2), dest)]);

        SubUnit land = next.SubUnits.First(unit => unit.Id == BattleWorld.Id(UnitType.Infantry, 2));
        Assert.Equal(dest, land.Cell);
        Assert.Null(land.EmbarkedOn);
    }

    /// <summary>Opposing march moves embarked land with its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: cargo follows a ship that marches.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposingMarchMovesEmbarkedLandWithItsCarrier()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell dest = Neighbor(center);
        SubUnitId ship = BattleWorld.Id(UnitType.Naval, 1);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Naval, 1, center), BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center, ship));

        Battle next = BattleProjection.AfterOpposingMarches(context, new MarchPlanCache(), [new BeatMove(ship, dest)]);

        Assert.Equal(dest, next.SubUnits.First(unit => unit.Id == BattleWorld.Id(UnitType.Infantry, 1)).Cell);
    }

    /// <summary>Opposing march ignores sub units of the lead.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: the opposing projection moves nothing of the other party.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposingMarchIgnoresSubUnitsOfTheLead()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, center));

        Battle next = BattleProjection.AfterOpposingMarches(context, new MarchPlanCache(), [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), Neighbor(center))]);

        Assert.Equal(center, next.SubUnits[0].Cell);
    }

    /// <summary>Side march goes beyond one turn along a multi step path.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: a human's march on plains goes the whole way over several beats, so the unit ends at the far cell.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideMarchGoesBeyondOneTurnAlongAMultiStepPath()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HashSet<HexCell> near = [.. HexGrid.Disk(center, 1)];
        HexCell far = HexGrid.Disk(center, 3).First(cell => cell != center && !near.Contains(cell));
        BattleContext context = world.On(TerrainKind.Plains, 3, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, center));

        Battle next = BattleProjection.AfterMarches(context, new MarchPlanCache(), world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), far)]);

        Assert.Equal(far, next.SubUnits[0].Cell);
    }

    /// <summary>Side march moves a human sub unit within range.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning for a march of one cell.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideMarchMovesAHumanSubUnitWithinRange()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell dest = Neighbor(center);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, center));

        Battle next = BattleProjection.AfterMarches(context, new MarchPlanCache(), world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), dest)]);

        Assert.Equal(dest, next.SubUnits[0].Cell);
    }

    /// <summary>Side march does not move embarked cargo on its own.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: a human's cargo stays aboard when it is ordered to march.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideMarchDoesNotMoveEmbarkedCargoOnItsOwn()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        SubUnitId ship = BattleWorld.Id(UnitType.Naval, 1);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Human, UnitType.Naval, 1, center), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, center, ship));

        Battle next = BattleProjection.AfterMarches(context, new MarchPlanCache(), world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), Neighbor(center))]);

        SubUnit land = next.SubUnits.First(unit => unit.Id == BattleWorld.Id(UnitType.Infantry, 1));
        Assert.Equal(center, land.Cell);
        Assert.Equal(ship, land.EmbarkedOn);
    }

    /// <summary>Side march ignores sub units of another side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: orders for the other party's unit change nothing.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideMarchIgnoresSubUnitsOfAnotherSide()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center));

        Battle next = BattleProjection.AfterMarches(context, new MarchPlanCache(), world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), Neighbor(center))]);

        Assert.Equal(center, next.SubUnits[0].Cell);
    }

    /// <summary>Side march lets two units stack on the same empty cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two reference stacking tests for a human: two units may end on one empty cell.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideMarchLetsTwoUnitsStackOnTheSameEmptyCell()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell dest = Neighbor(center);
        HexCell other = HexGrid.Disk(center, 1).First(cell => cell != center && cell != dest);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, center), BattleWorld.Sub(world.Human, UnitType.Infantry, 2, other));

        Battle next = BattleProjection.AfterMarches(context, new MarchPlanCache(), world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), dest), new BeatMove(BattleWorld.Id(UnitType.Infantry, 2), dest)]);

        Assert.All(next.SubUnits, unit => Assert.Equal(dest, unit.Cell));
    }

    /// <summary>Side march lets a unit stack onto a friendly occupied cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: a unit may end on a cell that a friend holds.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideMarchLetsAUnitStackOntoAFriendlyOccupiedCell()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell occupied = world.Center;
        HexCell origin = Neighbor(occupied);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, occupied), BattleWorld.Sub(world.Human, UnitType.Infantry, 2, origin));

        Battle next = BattleProjection.AfterMarches(context, new MarchPlanCache(), world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 2), occupied)]);

        Assert.All(next.SubUnits, unit => Assert.Equal(occupied, unit.Cell));
    }

    /// <summary>Opposing march lets two units stack on the same empty cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning for the opposing party.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposingMarchLetsTwoUnitsStackOnTheSameEmptyCell()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell dest = Neighbor(center);
        HexCell other = HexGrid.Disk(center, 1).First(cell => cell != center && cell != dest);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center), BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, other));

        Battle next = BattleProjection.AfterOpposingMarches(context, new MarchPlanCache(), [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), dest), new BeatMove(BattleWorld.Id(UnitType.Infantry, 2), dest)]);

        Assert.All(next.SubUnits, unit => Assert.Equal(dest, unit.Cell));
    }

    /// <summary>A march onto a fortified cell of the other party is blocked.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: an attacker may not march onto a cell the defender has fortified.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchOntoAFortifiedCellOfTheOtherPartyIsBlocked()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell dest = Neighbor(center);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center));
        context = context with { Battle = context.Battle with { FortificationOwners = ImmutableSortedDictionary<HexCell, Owner>.Empty.Add(dest, world.Human) } };

        MovementOutcome outcome = MovementOutcomes.ForOpposing(context, new MarchPlanCache(), new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), dest));

        Assert.Equal(MovementBlock.FortifiedCell, outcome.Block);
    }

    /// <summary>A missile sub unit cannot march.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: the order is refused and the projection leaves the missile where it is.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileSubUnitCannotMarch()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Human, UnitType.Missile, 1, center));
        var order = new BeatMove(BattleWorld.Id(UnitType.Missile, 1), Neighbor(center));

        MovementOutcome outcome = MovementOutcomes.ForSide(context, new MarchPlanCache(), world.Human, order);
        Battle next = BattleProjection.AfterMarches(context, new MarchPlanCache(), world.Human, [order]);

        Assert.Equal(MovementBlock.MissileNoMarch, outcome.Block);
        Assert.Equal(center, next.SubUnits[0].Cell);
    }

    /// <summary>Embarked cargo follows only ships and air units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sync of embarked land: cargo takes the cell of a ship or an air unit and is left alone when its carrier is missing or is a land unit.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EmbarkedCargoFollowsOnlyShipsAndAirUnits()
    {
        BattleWorld world = BattleWorld.Start();
        SubUnitId ship = BattleWorld.Id(UnitType.Naval, 1);
        SubUnitId tank = BattleWorld.Id(UnitType.Armor, 1);
        ImmutableArray<SubUnit> units =
        [
            BattleWorld.Sub(world.Ai, UnitType.Naval, 1, world.Core[1]),
            BattleWorld.Sub(world.Ai, UnitType.Armor, 1, world.Core[2]),
            BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Core[0], ship),
            BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, world.Core[0], tank),
            BattleWorld.Sub(world.Ai, UnitType.Infantry, 3, world.Core[0], BattleWorld.Id(UnitType.Naval, 9)),
        ];

        ImmutableArray<SubUnit> synced = EmbarkedCargo.Sync(units);

        Assert.Equal(world.Core[1], synced[2].Cell);
        Assert.Equal(world.Core[0], synced[3].Cell);
        Assert.Equal(world.Core[0], synced[4].Cell);
    }

    /// <summary>Plan state movement debarks an ai land unit that is ordered away.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning for the plan state of a consultation.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlanStateMovementDebarksAnAiLandUnitThatIsOrderedAway()
    {
        BattleWorld world = BattleWorld.Start();
        SubUnitId ship = BattleWorld.Id(UnitType.Naval, 1);
        BattleContext context = world.With(BattleWorld.Sub(world.Ai, UnitType.Naval, 1, world.Core[0]), BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Core[0], ship));

        Battle next = PlanStateMovement.Apply(world.State, context.Battle, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), world.Core[1])]);

        SubUnit land = next.SubUnits.First(unit => unit.Id == BattleWorld.Id(UnitType.Infantry, 1));
        Assert.Equal(world.Core[1], land.Cell);
        Assert.Null(land.EmbarkedOn);
    }
}
