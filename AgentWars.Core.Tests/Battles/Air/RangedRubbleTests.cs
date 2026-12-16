using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;

namespace AgentWars.Core.Tests.Battles.Air;

/// <summary>Tests the rubble that ranged fire makes in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the three cases of the reference's <c>tacticalRangedInfrastructureRubble.test.ts</c>. The reference's rows are the map's cells and the match's rubble table here: a cell has a row when it holds a feature or has a kind of its own.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RangedRubbleTests
{
    /// <summary>Finds a core cell of some hex that the predicate accepts and builds a battle on that hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each case the kind of cell it needs without naming a cell.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A battle context and a core cell of its hex.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has no such cell.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="accepts">The test of a cell, with its hex and its tactical record.</param>
    internal static (BattleContext Context, HexCell Cell) Find(BattleWorld world, Func<StrategicHex, TacticalCell, bool> accepts)
    {
        foreach (StrategicHex hex in world.Map.Hexes.Values)
        {
            foreach (HexCell cell in BattleArea.For(world.Map, hex.Cell).Core)
            {
                if (world.Map.TacticalCells.TryGetValue(cell, out TacticalCell found) && accepts(hex, found))
                {
                    var battle = new Battle(BattleId.For(hex.Cell, 1, 1), hex.Cell, 1, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), []);
                    return (BattleContext.Of(world.Map, world.State, battle), cell);
                }
            }
        }

        throw new InvalidOperationException("The map has no such cell.");
    }

    /// <summary>Accepts a cell with no feature and the kind of its hex.</summary>
    /// <remarks>
    /// <para>Purpose: The cell that has no row of its own.</para>
    /// <para>When to use: As the test of <see cref="Find"/>.</para>
    /// <para>Expected outcome: True for a plain cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool Plain(StrategicHex hex, TacticalCell cell) => !cell.IsUrban && !cell.IsAirport && !cell.IsSeaport && cell.Terrain == hex.Terrain;

    /// <summary>Inserts a rubble row for a corridor cell that has no row.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "inserts rubble row when transport insert flags are set and no row exists".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The cell is rubble and no air unit is destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACorridorCellWithNoRowGetsARubbleRow()
    {
        var world = BattleWorld.Start();
        (BattleContext context, HexCell cell) = Find(world, Plain);

        DestructionOutcome outcome = RangedRubble.Apply(context, world.State, cell, true);

        Assert.Equal(1, outcome.Rubbled);
        Assert.Empty(outcome.AirUnits);
        Assert.True(outcome.State.Rubble.ContainsKey(cell));
        Assert.True(outcome.State.Rubble[cell].IsNone);
    }

    /// <summary>Leaves a cell with no row alone when it lies on no corridor, and a margin cell in every case.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "does not insert a row for a margin cell", and the branch of a cell with no row and no corridor.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No change and no row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarginCellAndACellOffTheCorridorGetNoRow()
    {
        var world = BattleWorld.Start();
        (BattleContext context, HexCell cell) = Find(world, Plain);
        HexCell margin = context.Area.Cells.First(candidate => !context.Area.IsCore(candidate) && world.Map.Profile.Resolutions.StrategicParentCell(candidate) != context.Battle.Hex);

        DestructionOutcome onMargin = RangedRubble.Apply(context, world.State, margin, true);
        DestructionOutcome offCorridor = RangedRubble.Apply(context, world.State, cell, false);

        Assert.Equal(0, onMargin.Rubbled);
        Assert.False(onMargin.State.Rubble.ContainsKey(margin));
        Assert.Equal(0, offCorridor.Rubbled);
        Assert.False(offCorridor.State.Rubble.ContainsKey(cell));
    }

    /// <summary>Rubbles a feature cell and a cell with a row of its own, and leaves rubble as it is.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "updates a facility row, a non-facility row, and leaves rubble unchanged".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The urban cell and the cell with its own kind turn to rubble, a rubble cell does not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFacilityRowAndAPlainRowTurnToRubbleAndRubbleStaysAsItIs()
    {
        var world = BattleWorld.Start();
        (BattleContext urbanContext, HexCell urban) = Find(world, (hex, cell) => cell.IsUrban && !cell.IsAirport);
        (BattleContext ownKindContext, HexCell ownKind) = Find(world, (hex, cell) => !cell.IsUrban && !cell.IsAirport && !cell.IsSeaport && cell.Terrain != hex.Terrain);

        DestructionOutcome facility = RangedRubble.Apply(urbanContext, world.State, urban, false);
        DestructionOutcome plain = RangedRubble.Apply(ownKindContext, world.State, ownKind, false);
        DestructionOutcome again = RangedRubble.Apply(urbanContext, facility.State, urban, false);

        Assert.Equal(1, facility.Rubbled);
        Assert.False(facility.State.Rubble[urban].IsUrban);
        Assert.Empty(facility.AirUnits);
        Assert.Equal(1, plain.Rubbled);
        Assert.Equal(0, again.Rubbled);
        Assert.Equal(0, again.Stripped);
    }

    /// <summary>Strips a fortification and does not count the cell as changed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first branch, a fortified row.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One stripped fortification, no rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedCellLosesItsFortificationAndStaysIntact()
    {
        var world = BattleWorld.Start();
        (BattleContext context, HexCell cell) = Find(world, (hex, found) => found.IsUrban);
        MatchState fortified = world.State with { FortifiedCells = world.State.FortifiedCells.SetItem(context.Battle.Hex, [cell]) };

        DestructionOutcome outcome = RangedRubble.Apply(context, fortified, cell, false);

        Assert.Equal(1, outcome.Stripped);
        Assert.Equal(0, outcome.Rubbled);
        Assert.Empty(outcome.State.FortifiedCells[context.Battle.Hex]);
        Assert.False(outcome.State.Rubble.ContainsKey(cell));
    }

    /// <summary>Records an event for the kind of the cell before the rubble, and only when it changed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>recordTacticalRangedRubble</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An urban event for an urban cell, and none for a cell that holds nothing strikeable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RecordingNamesTheKindOfTheCellBeforeTheRubble()
    {
        var world = BattleWorld.Start();
        (BattleContext context, HexCell urban) = Find(world, (hex, cell) => cell.IsUrban && !cell.IsAirport && !cell.IsSeaport);
        ImmutableArray<HexCell> margin = [.. context.Area.Cells.Where(cell => !context.Area.IsCore(cell))];

        (MatchState state, InfrastructureEvent? lost) = RangedRubble.Record(context, world.State, urban);
        (_, InfrastructureEvent? none) = RangedRubble.Record(context, world.State, margin[0]);

        Assert.True(state.Rubble.ContainsKey(urban));
        Assert.Equal(new InfrastructureEvent(context.Battle.Hex, AgentWars.Core.Orders.StrikeTarget.Urban, 1, 0), lost);
        Assert.Null(none);
    }
}
