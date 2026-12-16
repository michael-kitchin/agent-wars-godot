using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests return fire, ranged input and terrain cover of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the tactical cases of the reference's <c>returnFireEligibility.test.ts</c>, its battle cover lookup case, and the carrier rule of <c>tacticalCombatInput.ts</c>. The cases of the missing battle or airport callback have no counterpart, because the port always has both.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReturnFireTests
{
    /// <summary>Makes a defender of the AI side on a cell, with plain terrain around it.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A context with the defender and the given kinds, and the defender.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The defender's type.</param>
    /// <param name="at">The defender's cell.</param>
    /// <param name="kinds">The cells whose kind is not plains.</param>
    /// <param name="airport">Whether the contested hex still holds an airport.</param>
    private static (BattleContext Context, SubUnit Defender) Setup(UnitType type, HexCell at, IEnumerable<(HexCell Cell, TerrainKind Kind)> kinds, bool airport = false)
    {
        var world = BattleWorld.Start();
        SubUnit defender = BattleWorld.Sub(world.Ai, type, 11, at);
        BattleContext context = world.With(defender);
        context = FireFixtures.Over(context with { State = context.State with { Infrastructure = context.State.Infrastructure.SetItem(world.Hex, new HexInfrastructure(1, airport ? 1 : 0, 1)) } }, FireFixtures.Terrain(kinds));
        return (context, defender);
    }

    /// <summary>Lets armor fire back at two steps on clear plains.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's reach expansion case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for armor at distance two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorFiresBackAtTwoStepsOnClearPlains()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell two = FireFixtures.Ring(world, at, 2)[0];
        (BattleContext context, SubUnit defender) = Setup(UnitType.Armor, at, []);

        Assert.True(ReturnFire.CanFireAt(context, defender, two));
    }

    /// <summary>Stops armor in a forest from firing back at two steps.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that a forest caps the range to one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False at two steps, true at one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorInAForestCannotFireBackAtTwoSteps()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell two = FireFixtures.Ring(world, at, 2)[0];
        HexCell one = FireFixtures.Ring(world, at, 1)[0];
        (BattleContext context, SubUnit defender) = Setup(UnitType.Armor, at, [(at, TerrainKind.Forest)]);

        Assert.False(ReturnFire.CanFireAt(context, defender, two));
        Assert.True(ReturnFire.CanFireAt(context, defender, one));
    }

    /// <summary>Lets every ground type fire back at an adjacent mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's adjacent mountain case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for armor, naval and infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReturnFireAtAnAdjacentMountainIsAllowed()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell one = FireFixtures.Ring(world, at, 1)[0];
        foreach (UnitType type in new[] { UnitType.Armor, UnitType.Naval, UnitType.Infantry })
        {
            (BattleContext context, SubUnit defender) = Setup(type, at, [(one, TerrainKind.Mountain)]);
            Assert.True(ReturnFire.CanFireAt(context, defender, one), type.ToString());
        }
    }

    /// <summary>Lets air fire back while the contested hex holds an airport, at any distance.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's two tactical air cases: an airport anywhere in the hex allows it even behind a mountain, none denies it. The reference reads the hex's airport count, so rubble on the air unit's own cell does not deny it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True with an airport, false without.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirFiresBackWhileTheHexHoldsAnAirport()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell one = FireFixtures.Ring(world, at, 1)[0];
        (BattleContext withAirport, SubUnit air) = Setup(UnitType.Air, at, [(one, TerrainKind.Mountain)], airport: true);
        (BattleContext without, SubUnit grounded) = Setup(UnitType.Air, at, [], airport: false);
        (BattleContext rubble, SubUnit buried) = Setup(UnitType.Air, at, [], airport: true);
        rubble = rubble with { Battle = rubble.Battle with { Rubble = [at] } };

        Assert.True(ReturnFire.CanFireAt(withAirport, air, one));
        Assert.False(ReturnFire.CanFireAt(without, grounded, one));
        Assert.True(ReturnFire.CanFireAt(rubble, buried, one));
        Assert.True(ReturnFire.CanFireAtAny(withAirport, air, [one, at]));
    }

    /// <summary>Leaves land aboard air and aboard ships at sea out of ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalEmbarkedLandExcludedFromRangedInput</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Excluded on an air carrier and on a ship on water, included on a ship on land or unembarked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EmbarkedLandIsExcludedFromRangedInputOnAirAndOnWater()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell other = FireFixtures.Ring(world, at, 1)[0];
        SubUnit ship = BattleWorld.Sub(world.Ai, UnitType.Naval, 21, at);
        SubUnit plane = BattleWorld.Sub(world.Ai, UnitType.Air, 22, other);
        SubUnit onShip = BattleWorld.Sub(world.Ai, UnitType.Infantry, 23, at, ship.Id);
        SubUnit onPlane = BattleWorld.Sub(world.Ai, UnitType.Armor, 24, other, plane.Id);
        SubUnit free = BattleWorld.Sub(world.Ai, UnitType.Infantry, 25, other);
        ImmutableArray<SubUnit> units = [ship, plane, onShip, onPlane, free];
        TacticalTerrain water = FireFixtures.Terrain([(at, TerrainKind.Water)]);
        TacticalTerrain land = FireFixtures.Terrain([(at, TerrainKind.Plains)]);

        Assert.True(ReturnFire.IsEmbarkedLandExcluded(water, units, onShip));
        Assert.False(ReturnFire.IsEmbarkedLandExcluded(land, units, onShip));
        Assert.True(ReturnFire.IsEmbarkedLandExcluded(land, units, onPlane));
        Assert.False(ReturnFire.IsEmbarkedLandExcluded(water, units, free));
        Assert.False(ReturnFire.IsEmbarkedLandExcluded(water, units, ship));
    }

    /// <summary>Reads the cover of battle cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's battle cover lookup case: a forest cell, an urban cell and an open cell, and a cell without a kind takes the hex's kind.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2 and 1 for forest, 1 for urban against air, 0 for open, 2 in a forest hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBattleCoverLookupReadsCellTerrainFlagsAndTheHexKind()
    {
        HexCell forest = BattleHexFixtures.Cell(10, 10);
        HexCell urban = BattleHexFixtures.Cell(10, 11);
        HexCell open = BattleHexFixtures.Cell(10, 12);
        var terrain = PlannerFixtures.Ground(TerrainKind.Plains, [(forest, TerrainKind.Forest)], null, PlannerFixtures.Flags(urban: [urban]));
        Func<HexCell, TerrainCoverShooter, int> lookup = BattleCover.Lookup(terrain);

        Assert.Equal(2, lookup(forest, TerrainCoverShooter.Surface));
        Assert.Equal(1, lookup(urban, TerrainCoverShooter.Air));
        Assert.Equal(0, lookup(open, TerrainCoverShooter.Surface));
        var forestHex = PlannerFixtures.Ground(TerrainKind.Forest, []);
        Assert.Equal(2, BattleCover.Of(forestHex, open, TerrainCoverShooter.Surface));
    }
}
