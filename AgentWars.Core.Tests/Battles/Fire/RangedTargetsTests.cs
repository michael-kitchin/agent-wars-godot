using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests the picking of ranged targets and the sweep for sub-units that were not ordered to fire.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>tacticalRangedTargetResolve.test.ts</c> and the baseline cases of <c>tacticalRangedBaselineEligibility.test.ts</c>.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RangedTargetsTests
{
    /// <summary>Makes a context of plain terrain with the given units.</summary>
    /// <remarks>
    /// <para>Purpose: Every case needs plains, except for the cells it names.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A context whose terrain is plains with the named kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The battle world.</param>
    /// <param name="kinds">The cells whose kind is not plains.</param>
    /// <param name="units">The sub-units.</param>
    private static BattleContext Plain(BattleWorld world, IEnumerable<(HexCell Cell, TerrainKind Kind)> kinds, params SubUnit[] units) =>
        FireFixtures.Over(world.With(units), FireFixtures.Terrain(kinds));

    /// <summary>Picks the nearer of two enemies.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case: a naval unit fires at the human one step away, not the one two steps away.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The near cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePickPrefersANearerEnemyOverAFartherOne()
    {
        var world = BattleWorld.Start();
        HexCell naval = world.Center;
        HexCell near = FireFixtures.Ring(world, naval, 1)[0];
        HexCell far = FireFixtures.Ring(world, naval, 2)[0];
        BattleContext context = Plain(world, [(naval, TerrainKind.Water)],
            BattleWorld.Sub(world.Ai, UnitType.Naval, 11, naval), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, near), BattleWorld.Sub(world.Human, UnitType.Infantry, 2, far));

        Assert.Equal(near, RangedTargets.PickClosestEnemy(context, BattleWorld.Id(UnitType.Naval, 11)));
    }

    /// <summary>Retargets a proposal that holds no enemy.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case: a proposed cell with no enemy gives way to the closest enemy cell.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The enemy's cell; a proposal that holds the enemy is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AProposalWithoutAnEnemyIsRetargetedToTheClosestEnemy()
    {
        var world = BattleWorld.Start();
        HexCell naval = world.Center;
        HexCell human = FireFixtures.Ring(world, naval, 1)[0];
        HexCell empty = FireFixtures.Ring(world, naval, 3)[0];
        BattleContext context = Plain(world, [(naval, TerrainKind.Water)],
            BattleWorld.Sub(world.Ai, UnitType.Naval, 11, naval), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, human));
        SubUnitId shooter = BattleWorld.Id(UnitType.Naval, 11);

        Assert.Equal(human, RangedTargets.Resolve(context, shooter, empty));
        Assert.Equal(human, RangedTargets.Resolve(context, shooter, human));
        Assert.Null(RangedTargets.Resolve(context, BattleWorld.Id(UnitType.Armor, 99), human));
    }

    /// <summary>Builds the battle of the sweep cases.</summary>
    /// <remarks>
    /// <para>Purpose: An AI armor and air unit next to a human infantry unit, on plains.</para>
    /// <para>When to use: By the sweep cases.</para>
    /// <para>Expected outcome: The context and the three cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The battle world.</param>
    private static (BattleContext Context, HexCell Armor, HexCell Enemy) SweepBattle(BattleWorld world)
    {
        HexCell armor = world.Center;
        HexCell[] ring = [.. FireFixtures.Ring(world, armor, 1)];
        BattleContext context = Plain(world, [],
            BattleWorld.Sub(world.Ai, UnitType.Armor, 11, armor), BattleWorld.Sub(world.Ai, UnitType.Air, 12, ring[0]), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, ring[1]));
        return (context, armor, ring[1]);
    }

    /// <summary>Gives a unit that the draft sends on a drop or a ferry no automatic strike, and a free air unit still gets one.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sweep did not look at drops or ferries, so its strike took the unit and the cleaning then lost the drop or the ferry. The port leaves such a unit alone.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Only the third air unit is swept to a strike, and a draft that itself orders a strike for the unit is left with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitWithADropOrAFerryInTheDraftGetsNoStrikeButAFreeAirUnitDoes()
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell[] ring = [.. FireFixtures.Ring(world, origin, 1)];
        BattleContext context = Plain(world, [],
            BattleWorld.Sub(world.Ai, UnitType.Air, 1, origin), BattleWorld.Sub(world.Ai, UnitType.Air, 2, origin), BattleWorld.Sub(world.Ai, UnitType.Air, 3, origin), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, ring[0]));
        SubUnitId dropper = BattleWorld.Id(UnitType.Air, 1);
        SubUnitId ferrier = BattleWorld.Id(UnitType.Air, 2);
        SubUnitId free = BattleWorld.Id(UnitType.Air, 3);
        var draft = BeatOrders.None with { Drops = [new BeatDrop(dropper, ring[1])], Ferries = [new BeatFerry(ferrier, ring[2])] };

        BeatOrders? swept = RangedTargets.WithTempo(context, draft, new HashSet<UnitId>(), world.Ai, new HashSet<SeatId>());

        Assert.Equal([free], swept!.Strikes.Select(strike => strike.Unit));
        Assert.Equal(draft.Drops, swept.Drops);
        Assert.Equal(draft.Ferries, swept.Ferries);
        BeatOrders striking = draft with { Strikes = [new BeatStrike(ferrier, ring[0], AgentWars.Core.Orders.StrikeTarget.Units)] };
        Assert.Contains(ferrier, RangedTargets.WithTempo(context, striking, new HashSet<UnitId>(), world.Ai, new HashSet<SeatId>())!.Strikes.Select(strike => strike.Unit));
    }

    /// <summary>Sweeps ranged fire and air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case: armor gets a ranged attack, air a strike at units, and the three exclusions keep a sub-unit silent. A model's own row survives the backfill, and no draft at all still produces the legal shots.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: As the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSweepEmitsRangedForGroundAndAStrikeForAir()
    {
        var world = BattleWorld.Start();
        (BattleContext context, HexCell armor, HexCell enemy) = SweepBattle(world);
        SubUnitId armorId = BattleWorld.Id(UnitType.Armor, 11);
        SubUnitId airId = BattleWorld.Id(UnitType.Air, 12);

        TempoAttacks all = RangedTargets.Tempo(new TempoAttackArgs { Battle = context, Player = world.Ai });
        Assert.Equal([new BeatFire(armorId, enemy)], all.Ranged);
        Assert.Equal([new BeatStrike(airId, enemy, AgentWars.Core.Orders.StrikeTarget.Units)], all.AirStrikes);

        TempoAttacks excluded = RangedTargets.Tempo(new TempoAttackArgs
        {
            Battle = context,
            Player = world.Ai,
            AlreadyAttacking = new HashSet<SubUnitId> { armorId },
            HoldFireParents = new HashSet<UnitId> { airId.Parent },
        });
        Assert.True(excluded.IsEmpty);

        var draft = BeatOrders.None with { Ranged = [new BeatFire(armorId, armor)] };
        BeatOrders? backfilled = RangedTargets.WithTempo(context, draft, new HashSet<UnitId>(), world.Ai, new HashSet<SeatId>());
        Assert.Equal([new BeatFire(armorId, armor)], backfilled?.Ranged);
        Assert.Single(backfilled?.Strikes ?? []);

        Assert.Single(RangedTargets.WithTempo(context, null, new HashSet<UnitId>(), world.Ai, new HashSet<SeatId>())?.Ranged ?? []);
    }

    /// <summary>Leaves a spared owner alone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fourth case: with only a spared owner in reach nothing is added, an ordered attack at it is kept, and the pick skips it unless the owner is not spared.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: As the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASubUnitWithOnlySparedOwnersInReachIsGivenNoAttack()
    {
        var world = BattleWorld.Start();
        (BattleContext context, _, HexCell enemy) = SweepBattle(world);
        SubUnitId armorId = BattleWorld.Id(UnitType.Armor, 11);
        HashSet<SeatId> spared = [world.Human.Seat ?? throw new InvalidOperationException("A seat")];

        TempoAttacks swept = RangedTargets.Tempo(new TempoAttackArgs { Battle = context, Player = world.Ai, SparedSides = spared });
        Assert.True(swept.IsEmpty);

        BeatOrders draft = BeatOrders.None with { Ranged = [new BeatFire(armorId, enemy)] };
        Assert.Same(draft, RangedTargets.WithTempo(context, draft, new HashSet<UnitId>(), world.Ai, spared));
        Assert.Null(RangedTargets.WithTempo(context, null, new HashSet<UnitId>(), world.Ai, spared));

        Assert.Null(RangedTargets.PickClosestEnemy(context, armorId, spared));
        Assert.Equal(enemy, RangedTargets.PickClosestEnemy(context, armorId));
    }

    /// <summary>Keeps a legal shot whose distance cannot be measured by H3.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's pentagon case: a legal shot across a face boundary is picked.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The crossing cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALegalShotAcrossAFaceBoundaryIsKept()
    {
        (AgentWars.Core.Maps.GameMap map, FireFixtures.CrossingPair pair) = FireFixtures.Crossing();
        var world = BattleWorld.Start();
        var battle = new Battle(BattleId.For(pair.Hex, 1, 1), pair.Hex, 1, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman),
            [BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, pair.Origin), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, pair.Crossing)]);
        var context = new BattleContext(map, world.State, battle, pair.Area, FireFixtures.Terrain(pair.Area.Cells.Select(cell => (cell, TerrainKind.Plains))));

        Assert.Equal(pair.Crossing, RangedTargets.PickClosestEnemy(context, BattleWorld.Id(UnitType.Infantry, 11)));
    }

    /// <summary>Gives a missile no target.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's missile case: a missile has no ranged baseline.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No legal cell and no pick.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileHasNoLegalRangedTarget()
    {
        var world = BattleWorld.Start();
        HexCell missile = world.Center;
        HexCell enemy = FireFixtures.Ring(world, missile, 1)[0];
        BattleContext context = Plain(world, [], BattleWorld.Sub(world.Ai, UnitType.Missile, 11, missile), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, enemy));
        SubUnitId id = BattleWorld.Id(UnitType.Missile, 11);

        Assert.Null(RangedTargets.PickClosestEnemy(context, id));
        Assert.Empty(RangedTargets.Legal(context, id));
    }

    /// <summary>Lists the legal cells in the area's order and counts infrastructure only when asked.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's legal target list includes strikeable infrastructure only when the caller names it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The enemy cell alone, then the enemy cell and the named cell, never the shooter's own cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LegalCellsHoldEnemiesAndAskedForInfrastructure()
    {
        var world = BattleWorld.Start();
        HexCell armor = world.Center;
        HexCell[] ring = [.. FireFixtures.Ring(world, armor, 1)];
        BattleContext context = Plain(world, [], BattleWorld.Sub(world.Ai, UnitType.Armor, 11, armor), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, ring[0]));
        SubUnitId id = BattleWorld.Id(UnitType.Armor, 11);

        Assert.Equal([ring[0]], RangedTargets.Legal(context, id));

        HashSet<HexCell> both = [ring[1], armor];
        Assert.Equal(context.Cells.Where(cell => cell == ring[0] || cell == ring[1]), RangedTargets.Legal(context, id, both.Contains));
    }

    /// <summary>Reads which types have a ranged baseline.</summary>
    /// <remarks>
    /// <para>Purpose: The two cases of <c>tacticalRangedBaselineEligibility.test.ts</c>: infantry, armor, naval and air have one, and a value that is no type does not. Missiles and trains have none either.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: As the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheFourFightingTypesHaveARangedBaseline()
    {
        Assert.All([UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air], type => Assert.True(BattleRanges.HasRangedBaseline(type)));
        Assert.False(BattleRanges.HasRangedBaseline(UnitType.Missile));
        Assert.False(BattleRanges.HasRangedBaseline((UnitType)999));
    }
}
