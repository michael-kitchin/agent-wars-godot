using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Air;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests of the melee of a battle beat.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>tacticalMeleeApply.test.ts</c> that read a battle, and adds the three-sided fight.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleMeleeTests
{
    /// <summary>Fights two infantry that share a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's co-located case: the melee is recorded on the contested cell, the count of units is kept and every removal has a kill edge.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cell fought, every die sits on it, and survivors plus removed equal the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposingUnitsOnOneCellFightThere()
    {
        var world = BattleWorld.Start();
        HexCell cell = world.Center;
        SubUnit mine = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, cell);
        SubUnit theirs = BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, cell);
        BattleContext context = FireFixtures.Over(world.With(mine, theirs), FireFixtures.Terrain([]));

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(0.49)));

        Assert.Contains(cell, result.CombatCells);
        Assert.NotEmpty(result.Dice);
        Assert.All(result.Dice, roll => Assert.Equal(cell, roll.Cell));
        Assert.Equal(2, result.Battle.SubUnits.Length + result.Removed.Length);
        Assert.Equal(result.Removed.Length, result.Kills.Length);
    }

    /// <summary>Adds the terrain bonus only while the terrain flag is on.</summary>
    /// <remarks>
    /// <para>Purpose: A face of 8 beats a naval attack of 7 and loses to a defense of 7 raised by the birth terrain. With the flag off the same face kills nothing.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The opposing ship falls with the flag on and nothing falls with it off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTerrainBonusCountsOnlyWhileItIsOn()
    {
        var world = BattleWorld.Start();
        HexCell cell = world.Center;
        SubUnit mine = BattleWorld.Sub(world.Human, UnitType.Naval, 1, cell);
        SubUnit theirs = BattleWorld.Sub(world.Ai, UnitType.Naval, 2, cell);
        MatchUnit template = world.State.Units.First(unit => unit.Owner == world.Human);
        MatchUnit parent = template with { Id = mine.Id.Parent, Cell = cell, Origin = template.Origin with { Terrain = TerrainKind.Coastal } };
        MatchState with = world.State with { Units = [.. world.State.Units, parent] };
        BattleContext context = FireFixtures.Over(world.With(mine, theirs) with { State = with }, FireFixtures.Terrain([(cell, TerrainKind.Coastal)]));
        BattleContext on = context with { State = with with { Settings = with.Settings with { Bonuses = with.Settings.Bonuses with { Terrain = BonusLevel.Low, Origin = BonusLevel.Off } } } };
        BattleContext off = context with { State = with with { Settings = with.Settings with { Bonuses = with.Settings.Bonuses with { Terrain = BonusLevel.Off, Origin = BonusLevel.Off } } } };

        MeleeResult withBonus = BattleMelee.Run(on, new BattleDice(new ScriptedRandomSource(AirRangedPhaseTests.Face(8))));
        MeleeResult without = BattleMelee.Run(off, new BattleDice(new ScriptedRandomSource(AirRangedPhaseTests.Face(8))));

        Assert.Equal([theirs.Id], withBonus.Removed.Select(unit => unit.Id));
        Assert.Empty(without.Removed);
    }

    /// <summary>Leaves a cell with one side alone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's skip case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No loss, no kill, no die, and the same battle object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CellsWithOneSideDoNotFight()
    {
        var world = BattleWorld.Start();
        BattleContext context = FireFixtures.Over(world.With(BattleWorld.Sub(world.Human, UnitType.Infantry, 1, world.Center), BattleWorld.Sub(world.Human, UnitType.Infantry, 2, world.Core[0])), FireFixtures.Terrain([]));

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(0.5)));

        Assert.Empty(result.Removed);
        Assert.Empty(result.Kills);
        Assert.Empty(result.Dice);
        Assert.Same(context.Battle, result.Battle);
    }

    /// <summary>Takes the infantry down with an air unit that melee destroys.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's air cargo case: the carrier and its passenger go, the siblings stay, and the passenger's kill edge names the carrier's killers.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Both are removed and the siblings survive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitLostInMeleeTakesItsCargoDown()
    {
        var world = BattleWorld.Start();
        HexCell contested = world.Center;
        HexCell humanAside = world.Core[0];
        HexCell enemyAside = world.Core[1];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, contested);
        SubUnit airSibling = new(new SubUnitId(air.Id.Parent, 2), world.Human, UnitType.Air, humanAside);
        SubUnit infantry = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, contested, air.Id);
        SubUnit infantrySibling = new(new SubUnitId(infantry.Id.Parent, 2), world.Human, UnitType.Infantry, humanAside);
        SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, contested);
        SubUnit armorSibling = new(new SubUnitId(armor.Id.Parent, 2), world.Ai, UnitType.Armor, enemyAside);
        BattleContext context = FireFixtures.Over(world.With(air, airSibling, infantry, infantrySibling, armor, armorSibling), FireFixtures.Terrain([]));

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(0)));

        Assert.DoesNotContain(result.Battle.SubUnits, unit => unit.Id == air.Id || unit.Id == infantry.Id);
        Assert.Contains(result.Removed, unit => unit.Id == air.Id);
        Assert.Contains(result.Removed, unit => unit.Id == infantry.Id);
        BattleKill carrierKill = result.Kills.First(edge => edge.Victim == air.Id);
        BattleKill cargoKill = result.Kills.First(edge => edge.Victim == infantry.Id);
        Assert.Equal(carrierKill.Killers, cargoKill.Killers);
        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == infantrySibling.Id);
        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == airSibling.Id);
    }

    /// <summary>Lets each side of a three-sided cell hit another side by draw.</summary>
    /// <remarks>
    /// <para>Purpose: Three owners roll every unit once, and each hit picks a victim side with one draw.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A victim belongs to a side other than the killers, whose rows name the hitting side's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThreeSidesChooseTheirVictimsByDraw()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        var world = new BattleWorld(map, state, Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), state.Seats[0].Home.Hexes[0]);
        Owner third = Owner.Of(new SeatId(3));
        HexCell cell = world.Center;
        SubUnit a = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, cell);
        SubUnit b = BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, cell);
        SubUnit c = BattleWorld.Sub(third, UnitType.Infantry, 3, cell);
        BattleContext context = FireFixtures.Over(world.With(a, b, c), FireFixtures.Terrain([]));

        MeleeResult result = BattleMelee.Run(context, new BattleDice(new ScriptedRandomSource(0)));

        Assert.Contains(cell, result.CombatCells);
        Assert.Equal(3, result.Dice.Length);
        Assert.NotEmpty(result.Kills);
        Assert.All(result.Kills, kill => Assert.DoesNotContain(kill.Victim, kill.Killers));
    }
}
