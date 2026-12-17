using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Air;
using AgentWars.Core.Tests.Battles.Beats;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests which cells of a battle hold infrastructure that fire can destroy.</summary>
/// <remarks>
/// <para>Purpose: Proves the order of the reference's <c>tacticalHasStrikeableInfrastructure</c>: core cells only, never rubble, then features, then corridors.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrikeableInfrastructureTests
{
    /// <summary>Accepts an urban core cell and refuses it once it is rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The urban branch and the rubble guard.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True, then false after the cell is rubble in the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUrbanCoreCellCountsUntilItIsRubble()
    {
        var world = BattleWorld.Start();
        (BattleContext context, HexCell urban) = RangedRubbleTests.Find(world, (hex, cell) => cell.IsUrban);
        BattleContext rubble = context with { Battle = context.Battle with { Rubble = [urban] } };

        Assert.True(StrikeableInfrastructure.Holds(context, urban));
        Assert.False(StrikeableInfrastructure.Holds(rubble, urban));
    }

    /// <summary>Refuses every margin cell.</summary>
    /// <remarks>
    /// <para>Purpose: The core-only rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for a margin cell, even one with a feature on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarginCellNeverCounts()
    {
        var world = BattleWorld.Start();
        BattleContext context = world.With();

        Assert.All(context.Area.Cells.Where(cell => !context.Area.IsCore(cell)), cell => Assert.False(StrikeableInfrastructure.Holds(context, cell)));
    }

    /// <summary>Finds a core cell on a road or railway, and a battle on its hex with no urban or seaport cell.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the corridor cases a cell that only the transport sides make strikeable.</para>
    /// <para>When to use: By the cases that need a corridor.</para>
    /// <para>Expected outcome: A context whose battle holds no urban, seaport or rubble cell, and the corridor cell.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has no such cell.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    internal static (BattleContext Context, HexCell Cell) FindCorridor(BattleWorld world)
    {
        foreach (StrategicHex hex in world.Map.Hexes.Values)
        {
            BattleArea area = BattleArea.For(world.Map, hex.Cell);
            var battle = new Battle(BattleId.For(hex.Cell, 1, 1), hex.Cell, 1, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), []);
            BattleContext context = BattleContext.Of(world.Map, world.State, battle with { Urban = [], Seaports = [], Airports = [], Rubble = [] });
            foreach (HexCell cell in area.Core.Where(candidate => !world.Map.TacticalCells.TryGetValue(candidate, out TacticalCell found) || (!found.IsUrban && !found.IsAirport && !found.IsSeaport)))
            {
                if (StrikeableInfrastructure.HasCorridor(world.Map, cell, new HashSet<HexCell>()) && area.Core.Any(near => near != cell && HexRange.Distance(near, cell) == 1))
                {
                    return (context, cell);
                }
            }
        }

        throw new InvalidOperationException("The map has no corridor cell.");
    }

    /// <summary>Counts a plain cell on a road or railway until rubble cuts it.</summary>
    /// <remarks>
    /// <para>Purpose: The transport corridor branch.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for a plain cell on a corridor, false when it is rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACorridorCellCountsUntilRubbleCutsIt()
    {
        var world = BattleWorld.Start();
        (BattleContext context, HexCell corridor) = FindCorridor(world);

        Assert.True(StrikeableInfrastructure.Holds(context, corridor));
        Assert.False(StrikeableInfrastructure.HasCorridor(world.Map, corridor, new HashSet<HexCell> { corridor }));
        Assert.False(StrikeableInfrastructure.Holds(context with { Battle = context.Battle with { Rubble = [corridor] } }, corridor));
    }
}
