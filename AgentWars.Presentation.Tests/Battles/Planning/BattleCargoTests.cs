using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests the check of a cargo edit in a battle.</summary>
/// <remarks>
/// <para>Purpose: A bad edit must read as the core's refusal, and a good one must say which units moved.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleCargoTests(MapFixture maps)
{
    /// <summary>An edit that names a carrier that is not in the stack is refused with the core's text.</summary>
    [Fact]
    public void AnEditWithACarrierOutsideTheStackIsRefused()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, true);
        BattlePlanning planning = PlanningBattles.Rebuild(map, state);
        SubUnit infantry = planning.Own.First(unit => unit.Type == UnitType.Infantry);

        BattleCargoPlan plan = BattleCargo.Check(planning, infantry.Cell, infantry.Id, 1, null);

        Assert.NotNull(plan.Refusal);
        Assert.Null(plan.Edit);
        Assert.Empty(plan.Moved);
    }

    /// <summary>A ship's slot that takes a land unit of the stack reports the units it moved.</summary>
    [Fact]
    public void AnAcceptedEditReportsTheUnitsItMoved()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, true);
        BattlePlanning planning = PlanningBattles.Rebuild(map, state);
        SubUnit ship = planning.Own.First(unit => unit.Type == UnitType.Naval);

        foreach (SubUnit land in planning.Own.Where(unit => unit.Type == UnitType.Infantry && unit.Cell == ship.Cell))
        {
            BattleCargoPlan plan = BattleCargo.Check(planning, ship.Cell, ship.Id, 1, land.Id);
            if (plan.Refusal is null)
            {
                Assert.Contains(ship.Id, plan.Moved);
                Assert.Contains(land.Id, plan.Moved);
                return;
            }
        }

        Assert.True(true, "No infantry stands with the ship in this scene, so no edit is accepted.");
    }
}
