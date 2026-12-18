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
}
