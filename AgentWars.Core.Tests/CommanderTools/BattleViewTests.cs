using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the battle form of the commander's view.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>buildTacticalAiPlanState</c> tests. The third case also checks that the seat is the one asked for, and its default of the other party has no port, because a view is always made for a seat.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: The view holds the footprint's cells and the sub-units, with cargo on its carrier's cell and each cell's own terrain.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleViewTests
{
    /// <summary>Narrows the view to the footprint and the sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: A view draws the battle's cells and its sub-units, not the strategic map.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: One unit with its id, standing on a cell of the footprint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewHoldsTheFootprintAndTheSubUnits()
    {
        BattleWorld world = BattleWorld.Start();
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Center);
        BattleView view = BattleToolFixtures.ViewOf(world, [infantry]);

        BattleViewUnit unit = Assert.Single(view.Units);

        Assert.Equal(world.Cells, view.Area.Cells);
        Assert.Equal(infantry.Id, unit.Unit.Id);
        Assert.True(view.Area.Contains(unit.Cell));
    }

    /// <summary>Uses the terrain of each cell, not the enclosing water parent.</summary>
    /// <remarks>
    /// <para>Purpose: A battle in a coastal hex holds both land and water cells.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A wetlands cell is not water, and a water cell is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewUsesTheTerrainOfEachCell()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        BattleView view = BattleToolFixtures.ViewOf(world, [], new Dictionary<HexCell, TerrainKind> { [line.Near] = TerrainKind.Wetlands, [line.Mid] = TerrainKind.Water });

        Assert.Equal(TerrainKind.Wetlands, view.Context.Terrain.KindAt(line.Near));
        Assert.False(view.IsWater(line.Near));
        Assert.True(view.IsWater(line.Mid));
    }

    /// <summary>Makes the view for the seat that is consulted and places cargo on its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The view belongs to the asking seat, and cargo stands where its ship stands.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A workspace of the AI holds a view of that seat, a workspace of a match with no battle holds none, and the cargo's anchor is its ship's cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewIsForTheConsultedSeatAndCargoStandsOnItsCarrier()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit ship = BattleWorld.Sub(world.Ai, UnitType.Naval, 1, line.Near);
        SubUnit cargo = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Mid, ship.Id);
        BattleView view = BattleToolFixtures.ViewOf(world, [ship, cargo]);
        MatchState state = view.Context.State with { Battle = view.Battle };

        var asked = new ConsultWorkspace(world.Map, state, view.Seat);
        var strategic = new ConsultWorkspace(world.Map, view.Context.State, view.Seat);

        Assert.Equal(view.Seat, asked.Battle?.Seat);
        Assert.Equal(line.Near, view.Anchor(cargo));
        Assert.Null(strategic.Battle);
    }
}
