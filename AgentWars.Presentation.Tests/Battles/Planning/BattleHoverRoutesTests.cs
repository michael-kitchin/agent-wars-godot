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

/// <summary>Tests the preview route to the pointer's cell.</summary>
/// <remarks>
/// <para>Purpose: A legal hover gives lines, an illegal one gives a crossed hex with the reason, and a mixed selection gives the reference's words.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleHoverRoutesTests(MapFixture maps)
{
    /// <summary>A near hex gives a preview line, the unit's own hex gives none, and a mixed selection is refused.</summary>
    [Fact]
    public void ANearHexGivesALineAndAMixedSelectionIsRefused()
    {
        BattlePlanning planning = PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, true));
        SubUnit infantry = planning.Own.First(row => row.Type == UnitType.Infantry);
        SubUnit air = planning.Own.First(row => row.Type == UnitType.Air);
        HexCell near = HexGrid.Disk(infantry.Cell, 1).First(cell => cell != infantry.Cell && planning.Context.Area.Contains(cell));

        HoverRoute route = BattleHoverRoutes.Of(planning, BattleDrafts.Empty, [TacticalLossIds.Encode(infantry.Id)], near);
        HoverRoute same = BattleHoverRoutes.Of(planning, BattleDrafts.Empty, [TacticalLossIds.Encode(infantry.Id)], infantry.Cell);
        HoverRoute mixed = BattleHoverRoutes.Of(planning, BattleDrafts.Empty, [TacticalLossIds.Encode(infantry.Id), TacticalLossIds.Encode(air.Id)], near);

        Assert.Null(route.InvalidAt);
        Assert.Null(route.Refusal);
        Assert.Single(route.Lines);
        Assert.True(route.Lines.All(line => line.Preview));
        Assert.Empty(same.Lines);
        Assert.Equal(near, mixed.InvalidAt);
        Assert.Equal(BattleOrderTexts.MixedAir, mixed.Refusal);
    }

    /// <summary>An aim in a battle draws a crimson arrow at a legal target, an X at a refused one, and nothing outside the footprint.</summary>
    [Fact]
    public void AnAimDrawsAnArrowAtALegalTargetAndAnXAtARefusedOne()
    {
        BattlePlanning planning = PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, true));
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        ImmutableArray<UnitId> selection = [TacticalLossIds.Encode(unit.Id)];
        HexCell[] enemyCells = [.. planning.Battle.SubUnits.Where(other => other.Owner != planning.Player).Select(other => other.Cell).Distinct().OrderBy(cell => HexLines.Distance(unit.Cell, cell) ?? 0)];
        HexCell empty = planning.Context.Cells.First(cell => planning.Battle.SubUnits.All(other => other.Cell != cell));
        HexCell outside = HexGrid.Disk(planning.Battle.Hex, 12).First(cell => !planning.Context.Cells.Contains(cell));
        PlanRequest Aim(HexCell target, AimMode mode = AimMode.Ranged) => new() { Selection = selection, Target = target, Mode = mode };

        HoverRoute shot = BattleAimRoutes.For(planning, Aim(enemyCells[0]));
        HoverRoute miss = BattleAimRoutes.For(planning, Aim(empty));

        OrderLineSpec line = Assert.Single(shot.Lines);
        Assert.Equal((OrderLineStyle.AttackSolid, unit.Cell, enemyCells[0]), (line.Style, line.Hexes[0], line.Hexes[1]));
        Assert.Null(shot.InvalidAt);
        Assert.Empty(miss.Lines);
        Assert.Equal(empty, miss.InvalidAt);
        Assert.Equal(HoverRoute.None, BattleAimRoutes.For(planning, Aim(outside)));
        Assert.Equal(HoverRoute.None, BattleAimRoutes.For(planning, Aim(enemyCells[0], AimMode.None)));
    }
}
