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
        SubUnit ship = state.Battle!.SubUnits.First(unit => unit.Type == UnitType.Naval && unit.Owner == Owner.Of(PlanningBattles.One));
        SubUnit land = state.Battle.SubUnits.First(unit => unit.Type == UnitType.Infantry && unit.Owner == ship.Owner);
        Battle stacked = state.Battle with { SubUnits = [.. state.Battle.SubUnits.Select(unit => unit.Id == land.Id ? unit with { Cell = ship.Cell } : unit)] };
        BattlePlanning planning = PlanningBattles.Rebuild(map, state with { Battle = stacked });

        BattleCargoPlan plan = BattleCargo.Check(planning, ship.Cell, ship.Id, 1, land.Id);

        Assert.Null(plan.Refusal);
        Assert.NotNull(plan.Edit);
        Assert.Equal(2, plan.Moved.Count);
        Assert.Contains(ship.Id, plan.Moved);
        Assert.Contains(land.Id, plan.Moved);
    }
}
