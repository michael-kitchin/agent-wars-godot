using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks the resolution of air drops.</summary>
/// <remarks>
/// <para>Purpose: Ports the drop cases of the reference's air drop tests onto a small match.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Infantry land and the air unit stays, or a defender that hits shoots the drop down.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirDropsTests
{
    /// <summary>A drop scenario: seat 1 air unit with two infantry aboard at its base, and a target within range.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the setup.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Ledger">The ledger.</param>
    /// <param name="Carrier">The air unit.</param>
    /// <param name="Target">The target hex.</param>
    /// <param name="Source">The scripted source.</param>
    private sealed record Scene(CombatLedger Ledger, MatchUnit Carrier, HexCell Target, ScriptedRandomSource Source);

    /// <summary>Builds the scene.</summary>
    /// <remarks>
    /// <para>Purpose: Two infantry aboard the air unit at the fixture's base, a land target within 3 hexes.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The scene.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The raw numbers that the dice will give.</param>
    private static Scene Start(params double[] values)
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell target = fixture.Land(near: true);
        (OrderFixture withOne, MatchUnit first) = fixture.WithOwn(fixture.Base, UnitType.Infantry, 71);
        (OrderFixture withTwo, MatchUnit second) = withOne.WithOwn(fixture.Base, UnitType.Infantry, 72);
        MatchState state = withTwo.State with { Units = [.. withTwo.State.Units.Select(unit => unit.Id == first.Id || unit.Id == second.Id ? unit with { Carrier = fixture.Air.Id } : unit)] };
        var source = new ScriptedRandomSource(values);
        return new Scene(new CombatLedger(fixture.Map, state, source), fixture.Air, target, source);
    }

    /// <summary>Adds an enemy unit of seat 2 at a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A defender for the drop.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The unit, already in the ledger's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="number">Its number.</param>
    private static MatchUnit Enemy(Scene scene, UnitType type, int number)
    {
        MatchState state = scene.Ledger.State;
        MatchUnit unit = MercenaryFixture.Unit(state, Owner.Of(new SeatId(2)), state.Seats[1].Code, type, scene.Target, number);
        scene.Ledger.State = state with { Units = [.. state.Units, unit] };
        return unit;
    }

    /// <summary>Infantry land on an empty hex and on an enemy hex without fire, and the air unit stays at its base.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the landing case, with a defender that has no weapon range.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every infantry unit aboard lands, loses its carrier, and nothing is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryLandAndTheAirUnitStays()
    {
        Scene empty = Start(0.0);
        AirDrops.Resolve(empty.Ledger, [new AirDropOrder(empty.Carrier.Id, empty.Target)]);
        Assert.Equal(0, empty.Source.Draws);
        AirDropRecord record = Assert.Single(empty.Ledger.Drops);
        Assert.True(record.ReturnsToBase);
        Assert.Equal(2, record.Infantry.Length);
        Assert.All(empty.Ledger.State.Units.Where(unit => record.Infantry.Contains(unit.Id)), unit => Assert.Equal((empty.Target, (UnitId?)null), (unit.Cell, unit.Carrier)));
        Assert.Equal(empty.Carrier.Cell, empty.Ledger.State.Units.First(unit => unit.Id == empty.Carrier.Id).Cell);

        Scene enemy = Start(0.0);
        Enemy(enemy, UnitType.Infantry, 1);
        AirDrops.Resolve(enemy.Ledger, [new AirDropOrder(enemy.Carrier.Id, enemy.Target)]);
        Assert.Equal(0, enemy.Source.Draws);
        Assert.True(Assert.Single(enemy.Ledger.Drops).ReturnsToBase);
    }

    /// <summary>The first defender misses and the second hits: the drop is shot down after two draws.</summary>
    /// <remarks>
    /// <para>Purpose: Each defender that can fire rolls a die from 1 to 20 against its own hit number, until one hits. The reference gave the first one a raw number that always hit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two draws with the faces 20 and 1, the air unit and both infantry lost, and whole numbers logged as the faces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefenderThatMissesLeavesTheShotToTheNext()
    {
        Scene scene = Start(Raw(20), Raw(1));
        MatchUnit first = Enemy(scene, UnitType.Armor, 1);
        MatchUnit second = Enemy(scene, UnitType.Armor, 2);
        AirDrops.Resolve(scene.Ledger, [new AirDropOrder(scene.Carrier.Id, scene.Target)]);
        Assert.Equal(2, scene.Source.Draws);
        Assert.Equal([(DieRollKind.AntiAir, first.Owner, 20.0), (DieRollKind.AntiAir, second.Owner, 1.0)], scene.Ledger.AirDice.Select(roll => (roll.Kind, roll.Owner, roll.Face)));
        AirDropRecord record = Assert.Single(scene.Ledger.Drops);
        Assert.False(record.ReturnsToBase);
        Assert.Empty(record.Infantry);
        Assert.DoesNotContain(scene.Ledger.State.Units, unit => unit.Id == scene.Carrier.Id || unit.Carrier == scene.Carrier.Id);
        Assert.Equal([LossCause.AntiAir, LossCause.DropLost, LossCause.DropLost], scene.Ledger.Losses.Select(loss => loss.Cause));
        Assert.Equal(scene.Target, scene.Ledger.Losses[0].Cell);
    }

    /// <summary>When every defender misses, the infantry land beside them, with one draw for each defender that can fire.</summary>
    /// <remarks>
    /// <para>Purpose: A drop on a defended hex succeeds when all shots miss. The landed infantry stand in the hex with the living defenders and fight in the melee of the same turn, as infantry already did against defenders that could not fire.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two draws, both infantry in the target hex, the air unit alive, no loss.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WhenEveryDefenderMissesTheInfantryLand()
    {
        Scene scene = Start(Raw(20), Raw(20));
        Enemy(scene, UnitType.Armor, 1);
        Enemy(scene, UnitType.Armor, 2);
        Enemy(scene, UnitType.Infantry, 3);
        AirDrops.Resolve(scene.Ledger, [new AirDropOrder(scene.Carrier.Id, scene.Target)]);
        Assert.Equal(2, scene.Source.Draws);
        AirDropRecord record = Assert.Single(scene.Ledger.Drops);
        Assert.True(record.ReturnsToBase);
        Assert.Equal(2, record.Infantry.Length);
        Assert.Empty(scene.Ledger.Losses);
        Assert.Contains(scene.Ledger.State.Units, unit => unit.Id == scene.Carrier.Id);
        Assert.Equal(3 + 2, scene.Ledger.State.Units.Count(unit => unit.Cell == scene.Target));
    }

    /// <summary>Infantry that landed on a defended hex after every defender missed fight in the melee of the same turn.</summary>
    /// <remarks>
    /// <para>Purpose: The landed infantry stand in the hex with the living defenders, so the melee that follows the drop must roll for them and for the defenders.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: After the drop, the melee of the same ledger rolls at the target hex for the dropper's side as well as for the defender's side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryThatLandedOnADefendedHexFightInTheSameTurnsMelee()
    {
        Scene scene = Start(Raw(20), 0.5);
        Enemy(scene, UnitType.Armor, 1);
        Enemy(scene, UnitType.Infantry, 3);
        Owner dropper = scene.Carrier.Owner;
        AirDrops.Resolve(scene.Ledger, [new AirDropOrder(scene.Carrier.Id, scene.Target)]);
        Assert.Equal(2, Assert.Single(scene.Ledger.Drops).Infantry.Length);

        TurnCombat.ResolveMelee(scene.Ledger, new HashSet<HexCell>());

        Assert.Contains(scene.Ledger.MeleeDice, roll => roll.Cell == scene.Target && roll.Owner == dropper);
        Assert.Contains(scene.Ledger.MeleeDice, roll => roll.Cell == scene.Target && roll.Owner != dropper);
    }

    /// <summary>The face of a drop's anti-air die is a whole number from 1 to 20.</summary>
    /// <remarks>
    /// <para>Purpose: The die is a normal d20, so no fraction is logged.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every raw number gives a whole face in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFaceOfADropDieIsAWholeNumberFromOneToTwenty()
    {
        foreach (double raw in new[] { 0.0, 0.0499, 0.5, 0.9999 })
        {
            Scene scene = Start(raw);
            Enemy(scene, UnitType.Armor, 1);
            AirDrops.Resolve(scene.Ledger, [new AirDropOrder(scene.Carrier.Id, scene.Target)]);
            double face = Assert.Single(scene.Ledger.AirDice).Face;
            Assert.Equal(Math.Floor(face), face);
            Assert.InRange(face, 1.0, 20.0);
        }
    }

    private static double Raw(int face) => (face - 0.5) / CombatValues.DieSides;

    /// <summary>A defender without a weapon range never fires and nothing is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: Only units with a weapon range of 1 or more fire at a drop.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Infantry defenders draw nothing and the drop lands.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefenderWithoutARangeDrawsNothing()
    {
        Scene scene = Start(0.0);
        Enemy(scene, UnitType.Infantry, 1);
        Enemy(scene, UnitType.Infantry, 2);
        AirDrops.Resolve(scene.Ledger, [new AirDropOrder(scene.Carrier.Id, scene.Target)]);
        Assert.Equal(0, scene.Source.Draws);
        Assert.Empty(scene.Ledger.AirDice);
    }

    /// <summary>A drop that carries no infantry, or whose air unit is gone, is skipped without a draw.</summary>
    /// <remarks>
    /// <para>Purpose: The check is made again and the cargo is read at the time of the drop.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No record and no draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADropWithoutCargoIsSkipped()
    {
        Scene scene = Start(0.0);
        Enemy(scene, UnitType.Armor, 1);
        scene.Ledger.State = scene.Ledger.State with { Units = [.. scene.Ledger.State.Units.Select(unit => unit with { Carrier = null })] };
        AirDrops.Resolve(scene.Ledger, [new AirDropOrder(scene.Carrier.Id, scene.Target), new AirDropOrder(new UnitId(scene.Carrier.Id.Side, UnitType.Air, 99), scene.Target)]);
        Assert.Empty(scene.Ledger.Drops);
        Assert.Equal(0, scene.Source.Draws);
    }

    /// <summary>A defender that sits out the fight does not fire at the drop.</summary>
    /// <remarks>
    /// <para>Purpose: Armor carried by an enemy air unit at the target does not shoot.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the enemy air unit rolls, and it shoots the drop down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefenderThatSitsOutDoesNotFireAtTheDrop()
    {
        Scene scene = Start(0.0);
        MatchUnit air = Enemy(scene, UnitType.Air, 1);
        MatchUnit armor = Enemy(scene, UnitType.Armor, 2);
        scene.Ledger.State = scene.Ledger.State with { Units = [.. scene.Ledger.State.Units.Select(unit => unit.Id == armor.Id ? unit with { Carrier = air.Id } : unit)] };
        AirDrops.Resolve(scene.Ledger, [new AirDropOrder(scene.Carrier.Id, scene.Target)]);
        Assert.Equal(UnitType.Air, Assert.Single(scene.Ledger.AirDice).Unit);
    }
}
