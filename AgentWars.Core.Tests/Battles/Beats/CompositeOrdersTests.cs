using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Air;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of the projection of a side's orders through the phases of a beat.</summary>
/// <remarks>
/// <para>Purpose: Ports the four cases of the reference's <c>tacticalCompositeOrdersApply.test.ts</c>.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CompositeOrdersTests
{
    /// <summary>Opens the same scripted stream for every sequence.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case choose the faces that every die rolls.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A source that always gives the scripted draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class ConstantSources(params double[] values) : IRandomSources
    {
        /// <summary>Opens a stream that repeats one value.</summary>
        /// <remarks>
        /// <para>Purpose: Fixes the dice of a case.</para>
        /// <para>When to use: By the phases that open a stream.</para>
        /// <para>Expected outcome: The scripted source.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public IRandomSource Open(RandomSequence stream) => new ScriptedRandomSource(values);
    }

    /// <summary>Builds orders with ranged fire and boarding only.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A set of orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BeatOrders Orders(IEnumerable<BeatFire> ranged, IEnumerable<BeatEmbark>? embarks = null) =>
        BeatOrders.None with { Ranged = [.. ranged], Embarks = [.. embarks ?? []] };

    /// <summary>Strips naval ranged orders when the straight line crosses a mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's mountain case: ships cannot fire over a mountain.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The human unit survives every order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalRangedOrdersAreStrippedWhenTheLineCrossesAMountain()
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell far = FireFixtures.Ring(world, origin, 2)[0];
        IEnumerable<(HexCell, TerrainKind)> mountains = HexGrid.Disk(origin, 2).Select(cell => (cell, TerrainKind.Mountain));
        SubUnit[] ships = [.. Enumerable.Range(1, 3).Select(number => BattleWorld.Sub(world.Ai, UnitType.Naval, number, origin))];
        SubUnit target = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, far);
        BattleContext context = FireFixtures.Over(world.With([.. ships, target]), FireFixtures.Terrain(mountains));

        CompositeResult result = CompositeOrders.Opponent(context, Orders(ships.Select(ship => new BeatFire(ship.Id, far))), new MarchPlanCache(), new ConstantSources(AirRangedPhaseTests.Face(1)));

        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == target.Id);
    }

    /// <summary>Removes one human sub-unit for each opposing ranged order that hits.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fifteen-ships case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The human unit is lost and the first ship survives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachOpposingRangedOrderCanRemoveOneHumanSubUnit()
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell far = FireFixtures.Ring(world, origin, 2)[0];
        SubUnit[] ships = [.. Enumerable.Range(1, 15).Select(number => BattleWorld.Sub(world.Ai, UnitType.Naval, number, origin))];
        SubUnit target = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, far);
        BattleContext context = FireFixtures.Over(world.With([.. ships, target]), FireFixtures.Terrain([]));

        CompositeResult result = CompositeOrders.Opponent(context, Orders(ships.Select(ship => new BeatFire(ship.Id, far))), new MarchPlanCache(), new ConstantSources([.. Enumerable.Repeat(AirRangedPhaseTests.Face(1), 15), AirRangedPhaseTests.Face(20)]));

        Assert.DoesNotContain(result.Battle.SubUnits, unit => unit.Id == target.Id);
        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == ships[0].Id);
    }

    /// <summary>Boards land on a ship and keeps it on the ship's cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's boarding case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The land unit is aboard and stands on the ship's cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BoardingSetsTheCarrierAndSyncsTheCell()
    {
        var world = BattleWorld.Start();
        SubUnit ship = BattleWorld.Sub(world.Ai, UnitType.Naval, 1, world.Center);
        SubUnit land = BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, world.Center);
        BattleContext context = FireFixtures.Over(world.With(ship, land), FireFixtures.Terrain([]));

        CompositeResult result = CompositeOrders.Opponent(context, Orders([], [new BeatEmbark(land.Id, ship.Id)]), new MarchPlanCache(), new ConstantSources(0.5));

        SubUnit boarded = result.Battle.SubUnits.First(unit => unit.Id == land.Id);
        Assert.Equal(ship.Id, boarded.EmbarkedOn);
        Assert.Equal(world.Center, boarded.Cell);
    }

    /// <summary>Keeps the ledger of an air strike apart from the ledger of ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's support split case, searched over match seeds.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Some seed gives an air kill of the first enemy and a ranged kill of the second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SupportKeepsAirKillsApartFromRangedKills()
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell first = FireFixtures.Ring(world, origin, 1)[0];
        HexCell second = FireFixtures.Ring(world, origin, 1)[1];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, origin);
        SubUnit inf = BattleWorld.Sub(world.Human, UnitType.Infantry, 2, second);
        SubUnit infB = BattleWorld.Sub(world.Human, UnitType.Infantry, 3, first);
        SubUnit enemyOne = BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, first);
        SubUnit enemyTwo = BattleWorld.Sub(world.Ai, UnitType.Infantry, 12, second);
        BattleContext context = FireFixtures.Over(world.With(air, inf, infB, enemyOne, enemyTwo), FireFixtures.Terrain([]));
        BeatOrders orders = BeatOrders.None with
        {
            Strikes = [new BeatStrike(air.Id, first, StrikeTarget.Units)],
            Ranged = [new BeatFire(inf.Id, second), new BeatFire(infB.Id, second)],
        };

        bool found = false;
        for (uint seed = 0; !found && seed < 400; seed++)
        {
            CompositeResult result = CompositeOrders.Support(context with { State = context.State with { Seed = seed } }, orders, world.Human, new SeededRandomSources());
            AirRangedResult fire = result.Fire!;
            found = fire.KillsByAirStrike.Any(kill => kill.Killers.Contains(air.Id) && kill.Victim == enemyOne.Id)
                && fire.KillsByDirectFire.Any(kill => kill.Killers[0] == inf.Id && kill.Victim == enemyTwo.Id);
        }

        Assert.True(found, "Some match seed should give an air hit on the first enemy and a ranged kill of the second.");
    }

    /// <summary>Refuses a support projection when a boarding order fails its check.</summary>
    /// <remarks>
    /// <para>Purpose: The reference throws a rejection for the first invalid embark order.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The result holds the reason and the inputs unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SupportRefusesABoardingOrderThatFailsItsCheck()
    {
        var world = BattleWorld.Start();
        SubUnit land = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, world.Center);
        SubUnit ship = BattleWorld.Sub(world.Human, UnitType.Naval, 2, FireFixtures.Ring(world, world.Center, 1)[0]);
        BattleContext context = FireFixtures.Over(world.With(land, ship), FireFixtures.Terrain([]));

        CompositeResult result = CompositeOrders.Support(context, Orders([], [new BeatEmbark(land.Id, ship.Id)]), world.Human, new ConstantSources(0.5));

        Assert.Equal("Embark requires co-located land and naval units", result.Refusal);
        Assert.Same(context.Battle, result.Battle);
    }
}
