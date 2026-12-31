using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Air;

/// <summary>Tests of air strikes, drops and counter-fire on sub-units that take more than one hit.</summary>
/// <remarks>
/// <para>Purpose: An aircraft takes two anti-air successes, and every hit of the phase is counted once.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirStepLossTests
{
    private static double Hit => AirRangedPhaseTests.Face(1);

    private static double Miss => AirRangedPhaseTests.Face(20);

    private static readonly SubUnitId AirId = BattleWorld.Id(UnitType.Air, 1);

    private static (BattleContext Context, SubUnit Air, HexCell Target) Scene(params UnitType[] defenders)
    {
        var world = BattleWorld.Start();
        HexCell target = FireFixtures.Ring(world, world.Center, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, world.Center);
        IEnumerable<SubUnit> enemies = defenders.Select((type, index) => BattleWorld.Sub(world.Ai, type, 11 + index, target));
        return (FireFixtures.WithStepLosses(FireFixtures.Over(world.With([air, .. enemies]), FireFixtures.Terrain([]))), air, target);
    }

    /// <summary>One anti-air success damages the striker, the next defender still fires, and the second success destroys it.</summary>
    [Fact]
    public void TwoAntiAirSuccessesDestroyTheStriker()
    {
        (BattleContext context, SubUnit air, HexCell target) = Scene(UnitType.Armor, UnitType.Infantry);
        var casualties = new AirCasualties();
        var hits = new SubUnitHits(context.State.Settings);

        AirStrikeUnits.Resolve(context, context.Battle.SubUnits, air, target, (new BattleDice(new ScriptedRandomSource(Miss, Hit)), casualties, hits), null);

        Assert.Equal([AirId], casualties.ToRemove);
        Assert.Equal([AirId], hits.Damage.Select(row => row.Unit));
    }

    /// <summary>A carrier that was hit once lands its infantry and stays damaged.</summary>
    [Fact]
    public void ADropWithADamagedCarrierStillLands()
    {
        (BattleContext scene, _, HexCell target) = Scene(UnitType.Infantry);
        SubUnit rider = BattleWorld.Sub(BattleWorld.Start().Human, UnitType.Infantry, 1, BattleWorld.Start().Center, AirId);
        BattleContext context = scene with { Battle = scene.Battle with { SubUnits = [.. scene.Battle.SubUnits, rider] } };
        var hits = new SubUnitHits(context.State.Settings);

        AirDropResult result = BattleAirDrops.Resolve(context, [new BeatDrop(AirId, target)], new HashSet<SubUnitId>(), new BattleDice(new ScriptedRandomSource(Hit)), hits);

        Assert.Empty(result.Removed);
        Assert.Equal(target, result.Units.Single(unit => unit.Id == rider.Id).Cell);
        Assert.Equal(1, hits.Write(result.Units).Single(unit => unit.Id == AirId).StepsLost);
    }

    /// <summary>A successful counter-fire roll costs the striker one step.</summary>
    [Fact]
    public void CounterFireCostsOneStep()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell urban) = RangedRubbleTests.Find(world, (hex, cell) => cell.IsUrban && !cell.IsAirport && !cell.IsSeaport);
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, urban);
        BattleContext context = FireFixtures.WithStepLosses(found with { Battle = found.Battle with { SubUnits = [air] } });
        var casualties = new AirCasualties();
        var hits = new SubUnitHits(context.State.Settings);

        BattleInfrastructure.Strike(context, context.State, air, (urban, StrikeTarget.Urban), (new BattleDice(new ScriptedRandomSource(Hit)), casualties, hits));

        Assert.Empty(casualties.ToRemove);
        Assert.Equal([AirId], hits.Damage.Select(row => row.Unit));
    }

    /// <summary>An air strike and then ranged fire on the same armor cost two steps.</summary>
    [Fact]
    public void AStrikeAndRangedFireCostTwoSteps()
    {
        var world = BattleWorld.Start();
        HexCell target = world.Center;
        HexCell near = FireFixtures.Ring(world, target, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, near);
        SubUnit gun = BattleWorld.Sub(world.Human, UnitType.Armor, 3, near);
        SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 2, target);
        BattleContext context = FireFixtures.WithStepLosses(FireFixtures.Over(world.With(air, gun, armor), FireFixtures.Terrain([])));
        var orders = new AirRangedOrders([new BeatStrike(air.Id, target, StrikeTarget.Units)], [new BeatFire(gun.Id, target)], []);

        // The strike hits and the armor's anti-air misses, then the shot hits and the return fire misses.
        AirRangedResult result = AirRangedPhase.Run(context, orders, null, new ScriptedRandomSource(Hit, Miss, Hit, Miss));

        Assert.Equal(2, result.Battle.SubUnits.Single(unit => unit.Id == armor.Id).StepsLost);
        Assert.Equal([armor.Id, armor.Id], result.Damaged.Select(row => row.Unit));
    }
}
