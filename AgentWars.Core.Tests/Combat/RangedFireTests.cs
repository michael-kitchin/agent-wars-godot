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
    /// <para>Expected outcome: The defender with the lowest casualty rank is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHitTakesTheFirstDefenderInCasualtyOrder()
    {
        (CombatLedger ledger, MatchUnit attacker, HexCell cell, _) = Start(UnitType.Armor, [UnitType.Infantry, UnitType.Armor], 0.0, 0.99, 0.99);
        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, cell)]);
        UnitLoss lost = Assert.Single(ledger.Losses);
        UnitType first = CombatValues.CompareCasualtyOrder(UnitType.Infantry, UnitType.Armor) <= 0 ? UnitType.Infantry : UnitType.Armor;
        Assert.Equal(first, lost.Unit.Type);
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
}
