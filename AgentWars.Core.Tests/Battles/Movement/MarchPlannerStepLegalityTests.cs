using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Battles.Movement.BattleHexFixtures;
using static AgentWars.Core.Tests.Battles.Movement.PlannerFixtures;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>The land step classification, its summaries and the line rules of land marches.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchPlannerStepLegalityTests
{
    /// <summary>Armor into a mountain without transport is base, with an infinite cost.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClassifyArmorIntoMountainWithoutTransportIsBase()
    {
        HexCell center = Cell(59, 69);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(neighbor, TerrainKind.Mountain)]);
        LandEnterStep step = LandMarchCosts.Classify(UnitType.Armor, center, neighbor, terrain, MarchWeather.None);

        Assert.Equal(LandEnterReason.Base, step.Reason);
        Assert.Equal(TacticalMovementCategory.Mountains, step.Category);
        Assert.False(double.IsFinite(step.AppliedCost));
    }

    /// <summary>Armor into an urban mountain uses the urban override.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClassifyArmorIntoUrbanMountainUsesTheUrbanOverride()
    {
        HexCell center = Cell(60, 70);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(neighbor, TerrainKind.Mountain)], flags: Flags(urban: [neighbor]));
        LandEnterStep step = LandMarchCosts.Classify(UnitType.Armor, center, neighbor, terrain, MarchWeather.None);

        Assert.Equal(LandEnterReason.Urban, step.Reason);
        Assert.Equal(1, step.AppliedCost);
        Assert.Equal(TacticalMovementCategory.Mountains, step.Category);
    }

    /// <summary>Armor into a mountain goal uses transport blocking with a corridor witness.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClassifyArmorIntoAMountainGoalUsesTransportBlockingWithACorridorWitness()
    {
        HexCell p = Cell(61, 71);
        HexCell m = FirstNeighbor(p);
        HexCell w = OtherNeighbor(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (w, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p, w) });
        LandEnterStep step = LandMarchCosts.Classify(UnitType.Armor, p, m, terrain, MarchWeather.None);

        Assert.Equal(LandEnterReason.TransportBlocking, step.Reason);
        Assert.Equal(0.5, step.AppliedCost);
        Assert.Equal(2.0, step.BudgetMultiplier);
        Assert.True(step.TransportEdgeActive);
        Assert.True(step.TransportContinuityAllowed);
    }

    /// <summary>The step summary lists transport blocking and then transport plains for an armor corridor through a mountain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SummaryListsTransportBlockingThenTransportPlainsForArmorThroughAMountain()
    {
        HexCell p = Cell(62, 72);
        HexCell m = FirstNeighbor(p);
        HexCell b = FarSide(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (b, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p, b), [b] = Road(b, m) });
        MarchStepContext context = Context(terrain, UnitType.Armor, [p, m, b], new MarchEnds(p, b));
        MarchPlan plan = MarchPlanner.Plan(context, 6);

        Assert.True(plan.Reachable);
        string? summary = LandMarchPlan.SummarizeLegality(context, plan.Path ?? []);
        Assert.NotNull(summary);
        Assert.Contains("mountains\u2192transport_blocking", summary, StringComparison.Ordinal);
        Assert.Contains("plains\u2192transport_plains", summary, StringComparison.Ordinal);
    }

    /// <summary>The step detail has one row with the goal and the transport flags for a mountain transport step.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DetailListsTheTransportFlagsOfAMountainStep()
    {
        HexCell p = Cell(63, 73);
        HexCell m = FirstNeighbor(p);
        HexCell w = OtherNeighbor(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (w, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p, w) });
        MarchStepContext context = Context(terrain, UnitType.Armor, [p, m, w], new MarchEnds(p, m));
        MarchPlan plan = MarchPlanner.Plan(context, 2);

        Assert.True(plan.Reachable);
        var details = LandMarchPlan.LegalityDetail(context, plan.Path ?? []);
        Assert.NotNull(details);
        Assert.Single(details);
        (HexCell from, HexCell to, LandEnterStep row) = details[0];
        Assert.Equal(m, to);
        Assert.Equal(p, from);
        Assert.Equal(LandEnterReason.TransportBlocking, row.Reason);
        Assert.Equal(2.0, row.BudgetMultiplier);
        Assert.True(row.TransportEdgeActive);
        Assert.True(row.TransportContinuityAllowed);
    }

    /// <summary>Armor cannot transit a blocked mountain when it has no transport mask row, so only the predecessor marks the approach.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorCannotTransitAMountainThatHasNoMaskRow()
    {
        HexCell p = Cell(64, 74);
        HexCell m = FirstNeighbor(p);
        HexCell b = FarSide(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (b, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m, b], new MarchEnds(p, b), 8);

        Assert.False(plan.Reachable);
    }

    /// <summary>Infantry can transit water when the water cell marks both entry and exit sides.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryTransitsWaterWhenTheWaterCellMarksEntryAndExit()
    {
        HexCell p = Cell(65, 75);
        HexCell w = FirstNeighbor(p);
        HexCell b = FarSide(w, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (w, TerrainKind.Water), (b, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, w), [w] = Road(w, p, b), [b] = Road(b, w) });
        MarchPlan plan = PlanOver(terrain, UnitType.Infantry, [p, w, b], new MarchEnds(p, b), 8);

        Assert.True(plan.Reachable);
        Assert.Equal(1.0, plan.TotalCost);
    }

    /// <summary>Infantry cannot enter a water goal when only plains marks the shared boundary, because the water lacks its head edge toward the plains.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryCannotEnterAWaterGoalWhenOnlyPlainsMarksTheBoundary()
    {
        HexCell p = Cell(69, 79);
        HexCell w = FirstNeighbor(p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (w, TerrainKind.Water)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, w), [w] = Road(w) });
        MarchPlan plan = PlanOver(terrain, UnitType.Infantry, [p, w], new MarchEnds(p, w), 4);

        Assert.False(plan.Reachable);
    }

    /// <summary>Infantry reaches a water goal at plains cost when the boundary is marked on both adjacent cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryReachesAWaterGoalAtPlainsCostWhenBothCellsMarkTheBoundary()
    {
        HexCell a = Cell(70, 80);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Water)], Paired(a, b, LineMode.Road));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, a, b, 4);

        Assert.True(plan.Reachable);
        Assert.Equal(0.5, plan.TotalCost);
    }

    /// <summary>An infantry urban neighbor uses the road divisor on a road link when both cells carry masks.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryUrbanNeighborUsesTheRoadDivisorOnARoadLink()
    {
        HexCell a = Cell(74, 84);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Plains)], Paired(a, b, LineMode.Road), flags: Flags(urban: [b]));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, a, b, 2);

        Assert.True(plan.Reachable);
        Assert.Equal(0.5, plan.TotalCost);
    }

    /// <summary>An infantry forest neighbor on a road costs the same as plains on a road.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryForestNeighborOnARoadCostsTheSameAsPlains()
    {
        HexCell a = Cell(75, 85);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Forest)], Paired(a, b, LineMode.Road));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, a, b, 4);

        Assert.True(plan.Reachable);
        Assert.Equal(0.5, plan.TotalCost);
    }

    /// <summary>Infantry can cross one water road cell onto plains that has no road.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryCrossesOneWaterRoadCellOntoPlainsWithNoRoad()
    {
        HexCell p = Cell(66, 76);
        HexCell w = FirstNeighbor(p);
        HexCell b = FarSide(w, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (w, TerrainKind.Water), (b, TerrainKind.Plains)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, w), [w] = Road(w, p) });
        MarchPlan plan = PlanOver(terrain, UnitType.Infantry, [p, w, b], new MarchEnds(p, b), 8);

        Assert.True(plan.Reachable);
        Assert.Equal(1.5, plan.TotalCost, 9);
    }

    /// <summary>Armor on a mountain road cannot step onto a neighboring mountain with no road.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorOnAMountainRoadCannotStepOntoAMountainWithNoRoad()
    {
        HexCell p = Cell(84, 94);
        HexCell m = FirstNeighbor(p);
        HexCell b = FarSide(m, p);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(p, TerrainKind.Plains), (m, TerrainKind.Mountain), (b, TerrainKind.Mountain)], new Dictionary<HexCell, TransportMasks> { [p] = Road(p, m), [m] = Road(m, p) });
        MarchPlan plan = PlanOver(terrain, UnitType.Armor, [p, m, b], new MarchEnds(p, b), 8);

        Assert.False(plan.Reachable);
    }

    /// <summary>An infantry plains neighbor uses the road divisor on a road-only link.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryPlainsNeighborUsesTheRoadDivisorOnARoadOnlyLink()
    {
        HexCell a = Cell(71, 81);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Plains)], Paired(a, b, LineMode.Road));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, a, b, 2);

        Assert.True(plan.Reachable);
        Assert.Equal(0.5, plan.TotalCost);
    }

    /// <summary>An infantry plains neighbor uses the rail divisor on a rail-only link.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryPlainsNeighborUsesTheRailDivisorOnARailOnlyLink()
    {
        HexCell a = Cell(72, 82);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Plains)], Paired(a, b, LineMode.Rail));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, a, b, 2);

        Assert.True(plan.Reachable);
        Assert.Equal(1 / 3.0, plan.TotalCost);
    }

    /// <summary>Rubble plains with a road costs one point for infantry and armor.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubblePlainsWithARoadCostsOneForInfantryAndArmor()
    {
        HexCell a = Cell(80, 90);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Plains)], Paired(a, b, LineMode.Road), Flags(rubble: [b]));
        foreach (UnitType type in new[] { UnitType.Infantry, UnitType.Armor })
        {
            MarchPlan plan = Plan(terrain, type, a, b, 4);

            Assert.True(plan.Reachable);
            Assert.Equal(1, plan.TotalCost);
        }
    }

    /// <summary>Infantry rubble on a mountain road costs one point.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryRubbleOnAMountainRoadCostsOne()
    {
        HexCell a = Cell(81, 91);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Mountain)], Paired(a, b, LineMode.Road), Flags(rubble: [b]));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, a, b, 4);

        Assert.True(plan.Reachable);
        Assert.Equal(1, plan.TotalCost);
    }

    /// <summary>Armor cannot enter rubble mountains with or without a road.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorCannotEnterRubbleMountainsWithOrWithoutARoad()
    {
        HexCell a = Cell(82, 92);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain withoutRoad = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Mountain)], flags: Flags(rubble: [b]));
        TacticalTerrain withRoad = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Mountain)], Paired(a, b, LineMode.Road), Flags(rubble: [b]));
        foreach (TacticalTerrain terrain in new[] { withoutRoad, withRoad })
        {
            Assert.False(Plan(terrain, UnitType.Armor, a, b, 8).Reachable);
        }
    }

    /// <summary>Infantry cannot enter rubble water with or without a road.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryCannotEnterRubbleWaterWithOrWithoutARoad()
    {
        HexCell a = Cell(83, 93);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain withoutRoad = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Water)], flags: Flags(rubble: [b]));
        TacticalTerrain withRoad = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Water)], Paired(a, b, LineMode.Road), Flags(rubble: [b]));
        foreach (TacticalTerrain terrain in new[] { withoutRoad, withRoad })
        {
            Assert.False(Plan(terrain, UnitType.Infantry, a, b, 8).Reachable);
        }
    }

    /// <summary>An infantry plains link uses the rail multiplier when both road and rail mark the traversed edge.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryPlainsLinkUsesTheRailMultiplierWhenRoadAndRailMarkTheEdge()
    {
        HexCell a = Cell(73, 83);
        HexCell b = FirstNeighbor(a);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(a, TerrainKind.Plains), (b, TerrainKind.Plains)], Paired(a, b, LineMode.Both));
        MarchPlan plan = Plan(terrain, UnitType.Infantry, a, b, 2);

        Assert.True(plan.Reachable);
        Assert.Equal(1 / 3.0, plan.TotalCost);
    }
}
