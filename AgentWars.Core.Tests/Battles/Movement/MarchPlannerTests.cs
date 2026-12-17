using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Battles.Movement.BattleHexFixtures;
using static AgentWars.Core.Tests.Battles.Movement.PlannerFixtures;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>The march planner's answers for the reference's planner cases.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchPlannerTests
{
    /// <summary>Armor cannot enter a mountain neighbor.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorCannotEnterAMountainNeighbor()
    {
        HexCell center = Cell(40, 50);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(neighbor, TerrainKind.Mountain)]);
        MarchPlan plan = Plan(terrain, UnitType.Armor, center, neighbor, 4);

        Assert.False(plan.Reachable);
    }

    /// <summary>Infantry can enter a mountain neighbor at increased movement cost.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryEntersAMountainNeighborAtDoubleCost()
    {
        HexCell center = Cell(41, 51);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(neighbor, TerrainKind.Mountain)]);
        MarchPlan plan = Plan(terrain, UnitType.Infantry, center, neighbor, 2);

        Assert.True(plan.Reachable);
        Assert.Equal(2, plan.TotalCost);
        Assert.True(plan.ReachableThisTurn);
    }

    /// <summary>Naval cannot leave water or coastal cells into plains.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotLeaveWaterIntoPlains()
    {
        HexCell center = Cell(42, 52);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Water), (neighbor, TerrainKind.Plains)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Naval cannot march between non-water forest cells under a water strategic parent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotMarchBetweenForestCellsUnderWater()
    {
        HexCell center = Cell(43, 53);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Forest), (neighbor, TerrainKind.Forest)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Naval can march between adjacent water cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalMarchesBetweenAdjacentWaterCells()
    {
        HexCell center = Cell(43, 53);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Water), (neighbor, TerrainKind.Water)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.True(plan.Reachable);
        Assert.Equal(1, plan.TotalCost);
    }

    /// <summary>The ship has no neighbor to move to when the only one is plains and it is in forest under water.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalHasNoMovableNeighborFromForestToPlainsUnderWater()
    {
        HexCell center = Cell(44, 54);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Forest), (neighbor, TerrainKind.Plains)]);

        Assert.False(MarchPlanner.NavalHasMovableNeighbor(center, new MarchSet([center, neighbor]), terrain));
    }

    /// <summary>The ship has no neighbor to move to between adjacent forest cells under water.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalHasNoMovableNeighborBetweenForestCellsUnderWater()
    {
        HexCell center = Cell(43, 53);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Forest), (neighbor, TerrainKind.Forest)]);

        Assert.False(MarchPlanner.NavalHasMovableNeighbor(center, new MarchSet([center, neighbor]), terrain));
    }

    /// <summary>Naval cannot move from coastal into plains under a water strategic parent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotLeaveCoastalIntoPlainsUnderWater()
    {
        HexCell center = Cell(44, 54);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Coastal), (neighbor, TerrainKind.Plains)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Naval cannot march between plains-only cells without seaport flags.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotMarchBetweenPlainsWithoutSeaports()
    {
        HexCell center = Cell(45, 55);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Plains), (neighbor, TerrainKind.Plains)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Naval cannot march between plains cells on strategic land even when the enclosing kind is coastal.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotMarchBetweenPlainsOnCoastalLand()
    {
        HexCell center = Cell(49, 59);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Coastal, [(center, TerrainKind.Plains), (neighbor, TerrainKind.Plains)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Naval cannot march between plains cells on inland strategic land.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotMarchBetweenPlainsOnInlandLand()
    {
        HexCell center = Cell(50, 60);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(center, TerrainKind.Plains), (neighbor, TerrainKind.Plains)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Naval cannot enter a mountain cell on a coastal strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotEnterMountainOnCoastalLand()
    {
        HexCell center = Cell(51, 61);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Coastal, [(center, TerrainKind.Plains), (neighbor, TerrainKind.Mountain)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Naval can step between adjacent water cells even when both carry seaport flags.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalStepsBetweenWaterCellsThatBothCarrySeaportFlags()
    {
        HexCell center = Cell(42, 52);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Coastal, [(center, TerrainKind.Water), (neighbor, TerrainKind.Water)], flags: Flags(seaports: [center, neighbor]));
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.True(plan.Reachable);
        Assert.Equal(1, plan.TotalCost);
    }

    /// <summary>Naval can enter a seaport from water but not chain a seaport to an adjacent seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalEntersASeaportFromWaterButNotFromSeaportToSeaport()
    {
        HexCell water = Cell(46, 56);
        HexCell port = FirstNeighbor(water);
        TacticalTerrain sea = Ground(TerrainKind.Water, [(water, TerrainKind.Water), (port, TerrainKind.Plains)], flags: Flags(seaports: [port]));
        MarchPlan enter = Plan(sea, UnitType.Naval, water, port, 3);

        Assert.True(enter.Reachable);
        Assert.Equal(1, enter.TotalCost);

        HexCell portA = Cell(47, 57);
        HexCell portB = FirstNeighbor(portA);
        TacticalTerrain ports = Ground(TerrainKind.Plains, [(portA, TerrainKind.Plains), (portB, TerrainKind.Plains)], flags: Flags(seaports: [portA, portB]));

        Assert.False(Plan(ports, UnitType.Naval, portA, portB, 3).Reachable);
    }

    /// <summary>Naval can march between adjacent ocean cells on a strategic water parent. The reference's ocean text has no typed kind, so the cells are water.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalMarchesBetweenAdjacentOceanCellsOnAWaterParent()
    {
        HexCell center = Cell(48, 58);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(center, TerrainKind.Water), (neighbor, TerrainKind.Water)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, center, neighbor, 3);

        Assert.True(plan.Reachable);
        Assert.Equal(1, plan.TotalCost);
    }

    /// <summary>Naval treats a cell with no kind of its own as the enclosing kind. The reference's blank override has no typed form, so the cell is left out of the kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalTreatsAnUnsetCellKindAsTheEnclosingKind()
    {
        HexCell a = Cell(50, 60);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(b, TerrainKind.Water)]);
        MarchPlan plan = Plan(terrain, UnitType.Naval, a, b, 3);

        Assert.True(plan.Reachable);
    }

    /// <summary>Infantry's forced urban enter cost is 1 even when the terrain kind is mountain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryUrbanEnterCostIsOneEvenOnMountains()
    {
        HexCell center = Cell(51, 61);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(neighbor, TerrainKind.Mountain)], flags: Flags(urban: [neighbor]));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, center, neighbor, 2);

        Assert.True(plan.Reachable);
        Assert.Equal(1, plan.TotalCost);
    }

    /// <summary>An infantry rubble neighbor costs 2 to enter.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryRubbleNeighborCostsTwo()
    {
        HexCell center = Cell(52, 62);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(neighbor, TerrainKind.Plains)], flags: Flags(rubble: [neighbor]));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, center, neighbor, 2);

        Assert.True(plan.Reachable);
        Assert.Equal(2, plan.TotalCost);
    }

    /// <summary>Naval cannot enter an urban cell from water.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotEnterAnUrbanCellFromWater()
    {
        HexCell water = Cell(53, 63);
        HexCell urban = FirstNeighbor(water);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(water, TerrainKind.Water), (urban, TerrainKind.Coastal)], flags: Flags(urban: [urban]));
        MarchPlan plan = Plan(terrain, UnitType.Naval, water, urban, 3);

        Assert.False(plan.Reachable);
    }

    /// <summary>Armor cannot use the plains price for a mountain goal when only the origin marks the edge.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorCannotUseTransportPlainsCostWithOneMarkedEdgeOnTheOrigin()
    {
        HexCell center = Cell(54, 64);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(center, TerrainKind.Plains), (neighbor, TerrainKind.Mountain)], new Dictionary<HexCell, TransportMasks> { [center] = Road(center, neighbor) });
        MarchPlan plan = Plan(terrain, UnitType.Armor, center, neighbor, 2);

        Assert.False(plan.Reachable);
    }

    /// <summary>Armor reaches a mountain goal at plains cost when the goal cell has a corridor witness, an entry and an exit side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorReachesAMountainGoalAtPlainsCostWithACorridorWitness()
    {
        HexCell p = Cell(58, 68);
        HexCell m = FirstNeighbor(p);
        HexCell w = OtherNeighbor(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (w, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p, w) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m, w], new MarchEnds(p, m), 2);

        Assert.True(plan.Reachable);
        Assert.Equal(0.5, plan.TotalCost);
    }

    /// <summary>The armor's first stop advances one hex when the budget is below the first step's cost but a path exists.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorFirstStopAdvancesOneHexWhenTheBudgetIsBelowTheFirstStep()
    {
        HexCell p = Cell(58, 68);
        HexCell m = FirstNeighbor(p);
        HexCell w = OtherNeighbor(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (w, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p, w) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m, w], new MarchEnds(p, m), 0.25);

        Assert.True(plan.Reachable);
        Assert.False(plan.ReachableThisTurn);
        Assert.Equal(m, plan.StopCell);
        Assert.True(plan.ConsumedFullPath);
    }

    /// <summary>The infantry's first stop stays at the origin when the movement budget is zero.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryFirstStopStaysAtTheOriginWithAZeroBudget()
    {
        HexCell center = Cell(39, 49);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(center, TerrainKind.Plains), (neighbor, TerrainKind.Plains)]);
        MarchPlan plan = Plan(terrain, UnitType.Infantry, center, neighbor, 0);

        Assert.True(plan.Reachable);
        Assert.Equal(center, plan.StopCell);
        Assert.False(plan.ConsumedFullPath);
    }

    /// <summary>Armor enters a mountain road from plains that has no road of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorEntersAMountainRoadFromPlainsWithNoRoadOfItsOwn()
    {
        HexCell p = Cell(67, 77);
        HexCell m = FirstNeighbor(p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p), [m] = Road(m, p) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m], new MarchEnds(p, m), 2);

        Assert.True(plan.Reachable);
        Assert.Equal(0.5, plan.TotalCost);
    }

    /// <summary>Armor reaches a mountain goal at plains cost when the boundary is marked on both adjacent cells, with no witness hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorReachesAMountainGoalWhenTheBoundaryIsMarkedOnBothCells()
    {
        HexCell p = Cell(68, 78);
        HexCell m = FirstNeighbor(p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m], new MarchEnds(p, m), 2);

        Assert.True(plan.Reachable);
        Assert.Equal(0.5, plan.TotalCost);
    }

    /// <summary>Armor cannot use a road link into a mountain when the head cell is rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorCannotUseARoadLinkIntoMountainWhenTheHeadCellIsRubble()
    {
        HexCell center = Cell(55, 65);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(center, TerrainKind.Plains), (neighbor, TerrainKind.Mountain)], new Dictionary<HexCell, TransportMasks> { [center] = Road(center, neighbor) }, Flags(rubble: [center]));
        MarchPlan plan = Plan(terrain, UnitType.Armor, center, neighbor, 2);

        Assert.False(plan.Reachable);
    }

    /// <summary>Armor can leave a mountain road onto plains that has no road.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorLeavesAMountainRoadOntoPlainsWithNoRoad()
    {
        HexCell p = Cell(56, 66);
        HexCell m = FirstNeighbor(p);
        HexCell b = FarSide(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (b, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m, b], new MarchEnds(p, b), 6);

        Assert.True(plan.Reachable);
        Assert.Equal(1.5, plan.TotalCost, 9);
    }

    /// <summary>Armor can march through a mountain when the corridor marks both entry and exit on the mountain cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorMarchesThroughAMountainWhenTheCorridorMarksEntryAndExit()
    {
        HexCell p = Cell(57, 67);
        HexCell m = FirstNeighbor(p);
        HexCell b = FarSide(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (b, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p, b), [b] = Road(b, m) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m, b], new MarchEnds(p, b), 6);

        Assert.True(plan.Reachable);
        Assert.Equal(1, plan.TotalCost, 9);
    }

    /// <summary>Armor routes from an off-road neighbor through a mountain when the approach marks the road only toward the mountain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorRoutesFromAnOffRoadNeighborThroughTheMountain()
    {
        HexCell p = Cell(75, 85);
        HexCell m = FirstNeighbor(p);
        HexCell x = OtherNeighbor(p, m);
        HexCell b = FarSide(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(x, TerrainKind.Plains), (p, TerrainKind.Plains), (m, TerrainKind.Mountain), (b, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p, b), [b] = Road(b, m) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [x, p, m, b], new MarchEnds(x, b), 8);

        Assert.True(plan.Reachable);
        Assert.Contains(m, plan.Path ?? []);
    }
}
