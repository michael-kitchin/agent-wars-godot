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

/// <summary>Tests the rows of the Orders tab for a battle.</summary>
/// <remarks>
/// <para>Purpose: Rows read "to code, hexes" with the battle's own codes, and no text holds a stand-in id.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleOrderRowsTests(MapFixture maps)
{
    /// <summary>A march row shows the code and distance, and the header counts the beat.</summary>
    [Fact]
    public void AMarchRowShowsTheCodeAndTheDistance()
    {
        BattlePlanning planning = PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, false));
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell near = HexGrid.Disk(unit.Cell, 1).First(cell => cell != unit.Cell && planning.Context.Area.Contains(cell));
        BattleDrafts drafts = BattleDrafts.Empty.With(new BeatMove(unit.Id, near));

        ImmutableArray<ImmutableArray<OrderRow>> groups = BattleOrderRows.Of(planning, drafts);
        OrderRow row = Assert.Single(groups[0]);

        Assert.Equal(4, groups.Length);
        Assert.StartsWith("→ " + planning.Context.Area.TryCode(near), row.Detail, StringComparison.Ordinal);
        Assert.EndsWith(" · 1h", row.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("3006", row.UnitName, StringComparison.Ordinal);
        Assert.Equal("2 queued for beat 3", BattleOrderRows.Header(2, 3));
    }
}
