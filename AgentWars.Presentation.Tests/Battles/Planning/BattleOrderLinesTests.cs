using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests the lines that a battle's drafts draw.</summary>
/// <remarks>
/// <para>Purpose: A march, a shot and a ferry must give the same line styles as the world map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleOrderLinesTests(MapFixture maps)
{
    /// <summary>A march gives a solid line from the unit's cell, and a shot gives a solid attack line.</summary>
    [Fact]
    public void AMarchAndAShotGiveTheWorldMapsStyles()
    {
        BattlePlanning planning = PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, false));
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell near = HexGrid.Disk(unit.Cell, 1).First(cell => cell != unit.Cell && planning.Context.Area.Contains(cell));
        HexCell enemy = planning.Battle.SubUnits.First(other => other.Owner != planning.Player).Cell;
        BattleDrafts drafts = BattleDrafts.Empty.With(new BeatMove(unit.Id, near)).With(new BeatFire(unit.Id, enemy));

        ImmutableArray<OrderLineSpec> lines = BattleOrderLines.Of(planning, drafts);

        Assert.Contains(lines, line => line.Style == OrderLineStyle.MovementSolid && line.Hexes[0] == unit.Cell && line.Hexes[^1] == near);
        Assert.Contains(lines, line => line.Style == OrderLineStyle.AttackSolid && line.Hexes[^1] == enemy);
    }

    /// <summary>A march of several beats follows its planned way, and two units of one stack each show theirs.</summary>
    /// <remarks>
    /// <para>Purpose: The dashed part must be the way the unit will take and not a straight line, and a stack that splits must show both marches.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongMarchFollowsItsWayAndASplitStackShowsBoth()
    {
        BattlePlanning planning = PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, false));
        SubUnit[] stack = [.. planning.Own.Where(row => row.Type == UnitType.Infantry).GroupBy(row => row.Cell).First(cell => cell.Count() >= 2).Take(2)];
        HexCell from = stack[0].Cell;
        HexCell[] far = [.. planning.Context.Cells.Order().Where(cell => HexRange.Distance(from, cell) >= 5 && BattleOrderLines.Marches(planning, [new BeatMove(stack[0].Id, cell)], preview: false).Lines.Length == 2).Take(2)];
        Assert.Equal(2, far.Length);

        ImmutableArray<OrderLineSpec> lines = BattleOrderLines.Of(planning, BattleDrafts.Empty.With(new BeatMove(stack[0].Id, far[0])).With(new BeatMove(stack[1].Id, far[1])));

        OrderLineSpec[] later = [.. lines.Where(line => line.Style == OrderLineStyle.MovementDashed)];
        Assert.Equal(far.ToHashSet(), later.Select(line => line.Hexes[^1]).ToHashSet());
        Assert.All(later, line => Assert.Contains(lines, first => first.Style == OrderLineStyle.MovementSolid && first.Hexes[0] == from && first.Hexes[^1] == line.Hexes[0]));
        Assert.All(later, line => Assert.All(line.Hexes.Zip(line.Hexes.Skip(1)), step => Assert.Equal(1, HexRange.Distance(step.First, step.Second))));
    }

    /// <summary>An illegal march gives no line and its reason.</summary>
    [Fact]
    public void AnIllegalMarchGivesItsReasonAndNoLine()
    {
        BattlePlanning planning = PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, false));
        SubUnit enemy = planning.Battle.SubUnits.First(other => other.Owner != planning.Player);

        (ImmutableArray<OrderLineSpec> lines, string? failure) = BattleOrderLines.Marches(planning, [new BeatMove(enemy.Id, enemy.Cell)], preview: false);

        Assert.Empty(lines);
        Assert.NotNull(failure);
    }
}
