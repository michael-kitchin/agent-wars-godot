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

/// <summary>Tests the ring of what the selected units reach.</summary>
/// <remarks>
/// <para>Purpose: Fire reaches its range inside the footprint, and a strike or a drop reaches all of it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleReachTests(MapFixture maps)
{
    /// <summary>Fire stays inside the footprint and inside the range, and a strike takes the whole footprint.</summary>
    [Fact]
    public void FireIsClippedAndAStrikeTakesTheWholeFootprint()
    {
        BattlePlanning planning = PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, true));
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);

        ImmutableSortedSet<HexCell> fire = BattleReach.Cells(planning, [unit], AimMode.Ranged);
        ImmutableSortedSet<HexCell> strike = BattleReach.Cells(planning, [unit], AimMode.Strike);

        Assert.All(fire, cell => Assert.True(planning.Context.Area.Contains(cell)));
        Assert.True(fire.Count < strike.Count);
        Assert.Equal(planning.Context.Cells.Length, strike.Count);
        Assert.NotEmpty(BattleReach.Perimeter(planning, [unit], AimMode.Ranged));
        Assert.Empty(BattleReach.Cells(planning, [unit], AimMode.Launch));
        Assert.Empty(BattleReach.Cells(planning, [], AimMode.Ranged));
    }
}
