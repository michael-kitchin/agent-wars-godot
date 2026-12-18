using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests that the rebuilt battle answers as the host's does.</summary>
/// <remarks>
/// <para>Purpose: The client warns before the host refuses, so a wrong rebuild would warn wrongly. The tests start real battles with the core, rebuild them from the viewer's views, and require equal destinations, targets, ranges and hit numbers for every sub-unit of the player.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattlePlanningTests(MapFixture maps)
{
    /// <summary>The cases: weather off, weather on, and a port hex with aircraft and ships.</summary>
    public static TheoryData<bool, bool> Cases => new() { { false, false }, { true, false }, { true, true } };

    /// <summary>The rebuilt battle gives the same answers for each of the player's sub-units.</summary>
    /// <param name="weather">Whether weather is on.</param>
    /// <param name="port">Whether the battle is on a port hex.</param>
    [Theory]
    [MemberData(nameof(Cases))]
    public void TheRebuiltBattleAnswersAsTheRealOneDoes(bool weather, bool port)
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, weather, port);
        BattleContext real = BattleContext.Of(map, state, state.Battle!);
        BattlePlanning rebuilt = PlanningBattles.Rebuild(map, state);

        SubUnit[] own = [.. state.Battle!.SubUnits.Where(unit => unit.Owner == rebuilt.Player)];
        Assert.NotEmpty(own);
        foreach (SubUnit unit in own)
        {
            SubUnit twin = rebuilt.Find(unit.Id)!;
            Assert.Equal(unit.Cell, twin.Cell);
            Assert.Equal(unit.EmbarkedOn, twin.EmbarkedOn);
            Assert.Equal(unit.IsMercenary, twin.IsMercenary);
            if (unit.Type == UnitType.Air)
            {
                Assert.Equal(FerryAirportRules.LegalDestinations(real.Battle, real.Cells, unit.Cell, unit.Owner).Order(), FerryAirportRules.LegalDestinations(rebuilt.Battle, rebuilt.Context.Cells, twin.Cell, twin.Owner).Order());
            }
            else
            {
                Assert.Equal(
                    LegalDestinations.For(real.Battle, real.Terrain, real.Cells, unit, real.FactsOf(unit)).Order(),
                    LegalDestinations.For(rebuilt.Battle, rebuilt.Context.Terrain, rebuilt.Context.Cells, twin, rebuilt.Context.FactsOf(twin)).Order());
            }

            Assert.Equal(RangedTargets.Legal(real, unit.Id).Order(), RangedTargets.Legal(rebuilt.Context, twin.Id).Order());
            Assert.Equal(FireTerrain.MaxRange(real.Terrain, unit.Type, unit.Cell), FireTerrain.MaxRange(rebuilt.Context.Terrain, twin.Type, twin.Cell));
            Assert.Equal(BattleHitNumbers.Ranged(real, unit), BattleHitNumbers.Ranged(rebuilt.Context, twin));
            Assert.Equal(BattleHitNumbers.MeleeAttack(real, unit), BattleHitNumbers.MeleeAttack(rebuilt.Context, twin));
            Assert.Equal(BattleHitNumbers.MeleeDefense(real, unit), BattleHitNumbers.MeleeDefense(rebuilt.Context, twin));
        }

        Assert.Equal(state.Battle.Beat, rebuilt.Battle.Beat);
        Assert.Equal(state.Battle.Weather is null, rebuilt.Battle.Weather is null);
    }

    /// <summary>A sub-unit is found by its stand-in ID and by its own.</summary>
    [Fact]
    public void ASubUnitIsFoundByItsStandInAndByItsOwnId()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        BattlePlanning rebuilt = PlanningBattles.Rebuild(map, state);
        SubUnit unit = rebuilt.Own.First();

        Assert.Same(unit, rebuilt.Find(unit.Id));
        Assert.Same(unit, rebuilt.Find(AgentWars.Core.Losses.TacticalLossIds.Encode(unit.Id)));
        Assert.Null(rebuilt.Find(new SubUnitId(new UnitId(unit.Id.Parent.Side, UnitType.Infantry, 9999), 1)));
    }
}
