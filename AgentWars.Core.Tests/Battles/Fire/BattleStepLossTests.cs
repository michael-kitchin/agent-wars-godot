using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Air;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests of melee, ranged fire and return fire on sub-units that take more than one hit.</summary>
/// <remarks>
/// <para>Purpose: Damage must be in the returned battle and must be found by the next hit.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleStepLossTests
{
    private static double Hit => AirRangedPhaseTests.Face(1);

    private static double Miss => AirRangedPhaseTests.Face(20);

    private static BattleContext Scene(BattleWorld world, params SubUnit[] units) =>
        FireFixtures.WithStepLosses(FireFixtures.Over(world.With(units), FireFixtures.Terrain([])));

    private static int[] Steps(IEnumerable<SubUnit> units) => [.. units.Select(unit => unit.StepsLost)];

    /// <summary>One hit on each side damages both and destroys no one, and the battle keeps the damage.</summary>
    [Fact]
    public void AMeleeHitDamagesAndTheBattleKeepsIt()
    {
        var world = BattleWorld.Start();
        HexCell cell = world.Center;
        BattleContext context = Scene(world, BattleWorld.Sub(world.Human, UnitType.Armor, 1, cell), BattleWorld.Sub(world.Ai, UnitType.Armor, 2, cell));

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(Hit)));

        Assert.Empty(result.Removed);
        Assert.Equal([1, 1], Steps(result.Battle.SubUnits));
        Assert.Equal(2, result.Damaged.Length);
    }

    /// <summary>Two hits on two armor damage both.</summary>
    [Fact]
    public void TwoMeleeHitsSpreadOverTwoArmor()
    {
        var world = BattleWorld.Start();
        HexCell cell = world.Center;
        BattleContext context = Scene(
            world,
            BattleWorld.Sub(world.Human, UnitType.Armor, 1, cell),
            BattleWorld.Sub(world.Human, UnitType.Armor, 3, cell),
            BattleWorld.Sub(world.Ai, UnitType.Armor, 2, cell),
            BattleWorld.Sub(world.Ai, UnitType.Armor, 4, cell));

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(Hit)));

        Assert.Empty(result.Removed);
        Assert.Equal([1, 1, 1, 1], Steps(result.Battle.SubUnits));
    }

    /// <summary>Hits beyond the steps destroy.</summary>
    [Fact]
    public void HitsBeyondTheStepsDestroy()
    {
        var world = BattleWorld.Start();
        HexCell cell = world.Center;
        SubUnit target = BattleWorld.Sub(world.Ai, UnitType.Infantry, 9, cell);
        BattleContext context = Scene(
            world,
            BattleWorld.Sub(world.Human, UnitType.Armor, 1, cell),
            BattleWorld.Sub(world.Human, UnitType.Armor, 2, cell),
            BattleWorld.Sub(world.Human, UnitType.Armor, 3, cell),
            target);

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(Hit)));

        Assert.Equal([target.Id], result.Removed.Select(unit => unit.Id));
        Assert.Equal(target.Id, Assert.Single(result.Damaged, row => row.Unit == target.Id).Unit);
    }

    /// <summary>A damaged victim of a three-sided melee stays in the draw.</summary>
    [Fact]
    public void AThreeSidedMeleeKeepsADamagedVictimInTheDraw()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        var world = new BattleWorld(map, state, Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), state.Seats[0].Home.Hexes[0]);
        HexCell cell = world.Center;
        BattleContext context = Scene(
            world,
            BattleWorld.Sub(world.Human, UnitType.Armor, 1, cell),
            BattleWorld.Sub(world.Ai, UnitType.Armor, 2, cell),
            BattleWorld.Sub(Owner.Of(new SeatId(3)), UnitType.Armor, 3, cell));

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(0)));

        Assert.Empty(result.Kills);
        Assert.Equal(3, result.Damaged.Length);
        Assert.Equal(3, Steps(result.Battle.SubUnits).Sum());
    }

    /// <summary>A second group of ranged fire finds the damage of the first.</summary>
    [Fact]
    public void TheSecondGroupFindsTheDamageOfTheFirst()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        var world = new BattleWorld(map, state, Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), state.Seats[0].Home.Hexes[0]);
        HexCell target = world.Center;
        HexCell near = FireFixtures.Ring(world, target, 1)[0];
        SubUnit first = BattleWorld.Sub(world.Human, UnitType.Armor, 1, near);
        SubUnit second = BattleWorld.Sub(Owner.Of(new SeatId(3)), UnitType.Armor, 3, near);
        SubUnit victim = BattleWorld.Sub(world.Ai, UnitType.Armor, 2, target);
        BattleContext context = Scene(world, first, second, victim);
        var orders = new AirRangedOrders([], [new BeatFire(first.Id, target), new BeatFire(second.Id, target)], []);

        AirRangedResult result = AirRangedPhase.Run(context, orders, null, new ScriptedRandomSource(Hit, Miss, Hit, Miss));

        Assert.Equal(2, result.Battle.SubUnits.Single(unit => unit.Id == victim.Id).StepsLost);
        Assert.Equal([victim.Id, victim.Id], result.Damaged.Select(row => row.Unit));
        Assert.Empty(result.Removed);
    }

    /// <summary>Return fire damages an attacker.</summary>
    [Fact]
    public void ReturnFireDamagesAnAttacker()
    {
        var world = BattleWorld.Start();
        HexCell target = world.Center;
        SubUnit shooter = BattleWorld.Sub(world.Human, UnitType.Armor, 1, FireFixtures.Ring(world, target, 1)[0]);
        SubUnit defender = BattleWorld.Sub(world.Ai, UnitType.Armor, 2, target);
        BattleContext context = Scene(world, shooter, defender);
        var orders = new AirRangedOrders([], [new BeatFire(shooter.Id, target)], []);

        AirRangedResult result = AirRangedPhase.Run(context, orders, null, new ScriptedRandomSource(Miss, Hit));

        Assert.Equal(1, result.Battle.SubUnits.Single(unit => unit.Id == shooter.Id).StepsLost);
        Assert.Equal(0, result.Battle.SubUnits.Single(unit => unit.Id == defender.Id).StepsLost);
    }

    /// <summary>A fortification takes a hit before a step is lost.</summary>
    [Fact]
    public void AFortificationAbsorbsBeforeAStepIsLost()
    {
        var world = BattleWorld.Start();
        HexCell target = world.Core[0];
        SubUnit shooter = BattleWorld.Sub(world.Human, UnitType.Armor, 1, FireFixtures.Ring(world, target, 1)[0]);
        SubUnit defender = BattleWorld.Sub(world.Ai, UnitType.Armor, 2, target);
        BattleContext context = Scene(world, shooter, defender);
        context = context with
        {
            State = context.State with { FortifiedCells = context.State.FortifiedCells.SetItem(world.Hex, [target]), Control = context.State.Control.SetItem(world.Hex, world.Ai) },
            Battle = context.Battle with { FortificationOwners = context.Battle.FortificationOwners.Add(target, world.Ai) },
        };
        var orders = new AirRangedOrders([], [new BeatFire(shooter.Id, target)], []);

        AirRangedResult result = AirRangedPhase.Run(context, orders, null, new ScriptedRandomSource(Hit, Miss));

        Assert.Empty(result.Damaged);
        Assert.Equal(0, result.Battle.SubUnits.Single(unit => unit.Id == defender.Id).StepsLost);
        Assert.Single(result.Fortifications);
    }
}
