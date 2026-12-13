using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks the resolution of ranged attacks and return fire.</summary>
/// <remarks>
/// <para>Purpose: Ports the ranged cases of the reference's combat tests onto a small match, with the attacker standing in the target hex so that every defender is in reach.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Hits fall in casualty order, a dying defender still fires, and a defender that cannot reach rolls nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RangedFireTests
{
    /// <summary>Builds a ledger with one attacker of seat 1 and the given enemy units of seat 2, all in one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the setup. A face of 1 hits and a face of 20 misses.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The ledger, the attacker, the hex and the scripted source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attackerType">The attacker's type.</param>
    /// <param name="enemies">The enemy types in creation order.</param>
    /// <param name="values">The numbers the dice will draw.</param>
    private static (CombatLedger Ledger, MatchUnit Attacker, HexCell Cell, ScriptedRandomSource Source) Start(UnitType attackerType, UnitType[] enemies, params double[] values)
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell cell = fixture.Land(near: true);
        MatchState state = fixture.State;
        MatchUnit attacker = MercenaryFixture.Unit(state, Owner.Of(new SeatId(1)), state.Seats[0].Code, attackerType, cell, 81);
        List<MatchUnit> units = [attacker];
        for (int index = 0; index < enemies.Length; index++)
        {
            units.Add(MercenaryFixture.Unit(state, Owner.Of(new SeatId(2)), state.Seats[1].Code, enemies[index], cell, 82 + index));
        }

        var source = new ScriptedRandomSource(values);
        return (new CombatLedger(fixture.Map, state with { Units = [.. units] }, source), attacker, cell, source);
    }

    /// <summary>A hit takes the first defender in casualty order and the defender fires back at the same time.</summary>
    /// <remarks>
    /// <para>Purpose: All dice of a group are rolled before the casualties fall.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One ranged loss, then one return fire loss, and three dice for an attacker and two defenders only when both can roll.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefenderThatDiesStillFiresBack()
    {
        (CombatLedger ledger, MatchUnit attacker, HexCell cell, _) = Start(UnitType.Armor, [UnitType.Armor], 0.0, 0.0);
        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, cell)]);
        Assert.Equal([DieRollKind.Ranged, DieRollKind.ReturnFire], ledger.RangedDice.Select(roll => roll.Kind));
        Assert.Equal([LossCause.RangedAttack, LossCause.ReturnFire], ledger.Losses.Select(loss => loss.Cause));
        Assert.Empty(ledger.State.Units);
    }

    /// <summary>A hit removes the defender that comes first in casualty order.</summary>
    /// <remarks>
    /// <para>Purpose: Casualty order decides who falls.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The infantry is lost and the armor stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHitTakesTheFirstDefenderInCasualtyOrder()
    {
        (CombatLedger ledger, MatchUnit attacker, HexCell cell, _) = Start(UnitType.Armor, [UnitType.Infantry, UnitType.Armor], 0.0, 0.99, 0.99);
        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, cell)]);
        UnitLoss lost = Assert.Single(ledger.Losses);
        Assert.Equal(UnitType.Infantry, lost.Unit.Type);
        Assert.Equal(LossCause.RangedAttack, lost.Cause);
        Assert.Equal(2, ledger.State.Units.Length);
    }

    /// <summary>A group with no defenders and no fortification draws nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing happens, and nothing is drawn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No dice, no draws, no losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyHexDrawsNothing()
    {
        (CombatLedger ledger, MatchUnit attacker, HexCell cell, ScriptedRandomSource source) = Start(UnitType.Armor, [], 0.0);
        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, cell)]);
        Assert.Equal(0, source.Draws);
        Assert.Empty(ledger.RangedDice);
        Assert.Empty(ledger.Losses);
    }

    /// <summary>An air defender without an airport does not fire back.</summary>
    /// <remarks>
    /// <para>Purpose: Return fire from the air needs an intact airport at the base.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the attacker rolls, and the air unit is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirDefenderWithoutAnAirportDoesNotFireBack()
    {
        (CombatLedger ledger, MatchUnit attacker, HexCell cell, ScriptedRandomSource source) = Start(UnitType.Armor, [UnitType.Air], 0.0);
        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, cell)]);
        Assert.Equal(1, source.Draws);
        Assert.Equal(DieRollKind.Ranged, Assert.Single(ledger.RangedDice).Kind);
        Assert.Equal(LossCause.RangedAttack, Assert.Single(ledger.Losses).Cause);
    }

    /// <summary>Return fire names the seat that hit.</summary>
    /// <remarks>
    /// <para>Purpose: When two seats defend one hex, the attacker learns which of them took its unit, and the other seat is not told that it did.</para>
    /// <para>When to use: After a change to return fire.</para>
    /// <para>Expected outcome: The loss names the owner of the defender whose die hit, also when another seat stands first in the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReturnFireLossNamesTheSeatWhoseDieHit()
    {
        var scene = new CombatScene(3);
        MatchUnit attacker = scene.Place(1, UnitType.Armor, scene.Land(0));
        scene.Place(2, UnitType.Infantry, scene.Land(0));
        scene.Place(2, UnitType.Armor, scene.Land(0));
        scene.Place(3, UnitType.Armor, scene.Land(0));
        (CombatLedger ledger, _) = scene.Ledger(0.99, 0.99, 0.0);
        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, scene.Land(0))]);
        UnitLoss lost = Assert.Single(ledger.Losses);
        Assert.Equal((attacker.Id, LossCause.ReturnFire, (Owner?)scene.OwnerOf(3)), (lost.Unit, lost.Cause, lost.By));
    }

    /// <summary>Cargo lost with its ship names the owner that sank the ship.</summary>
    /// <remarks>
    /// <para>Purpose: A seat is told the side behind each of its losses, and the cargo goes only when the phase ends.</para>
    /// <para>When to use: After a change to the losses of carriers.</para>
    /// <para>Expected outcome: Both losses name the attacker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoLostWithItsShipNamesTheAttacker()
    {
        var scene = new CombatScene(2);
        MatchUnit attacker = scene.Place(1, UnitType.Armor, scene.Land(0));
        MatchUnit ship = scene.Place(2, UnitType.Naval, scene.Land(0));
        MatchUnit passenger = scene.Place(2, UnitType.Missile, scene.Land(0));
        scene.SetCarrier(passenger.Id, ship.Id);
        (CombatLedger ledger, _) = scene.Ledger(0.0, 0.99);
        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, scene.Land(0))]);
        Assert.Equal([(ship.Id, LossCause.RangedAttack), (passenger.Id, LossCause.CarrierLost)], ledger.Losses.Select(loss => (loss.Unit, loss.Cause)));
        Assert.All(ledger.Losses, loss => Assert.Equal(attacker.Owner, loss.By));
    }
}
