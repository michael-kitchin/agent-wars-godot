using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks how fortifications absorb hits and fall to attackers.</summary>
/// <remarks>
/// <para>Purpose: Ports the ledger cases and the casualty-order cases of the reference's fortification tests.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Hits are absorbed, spent and counted as in the reference, and nothing is drawn when there is nothing to lose.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FortificationCombatTests
{
    /// <summary>Makes a ledger over a state with two fortified cells in one hex controlled by seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: A hex to defend, with scripted draws.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The ledger, its hex, the fixture and the scripted source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draws">The values the dice will give.</param>
    private static (CombatLedger Ledger, HexCell Hex, OrderFixture Fixture, ScriptedRandomSource Source) Start(params double[] draws)
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell hex = fixture.Base;
        HexCell[] tactical = [.. HexGrid.Children(hex, fixture.Map.Profile.Resolutions.Tactical).Order().Take(2)];
        MatchState state = fixture.State with { FortifiedCells = fixture.State.FortifiedCells.SetItem(hex, [.. tactical]) };
        var source = new ScriptedRandomSource(draws);
        return (new CombatLedger(fixture.Map, state, source), hex, fixture, source);
    }

    /// <summary>The controller's hits are absorbed until the fortifications are gone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ledger absorption case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two absorbed hits, each drawing one number and picking by its floor times the count, then a third that is not absorbed and draws nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheControllerIsAbsorbedUntilTheFortificationsAreGone()
    {
        (CombatLedger ledger, HexCell hex, OrderFixture fixture, ScriptedRandomSource source) = Start(0.9, 0.0);
        Owner owner = Owner.Of(OrderFixture.One);
        HexCell[] before = [.. ledger.State.FortifiedCells[hex]];
        Assert.True(FortificationCombat.AbsorbHit(ledger, hex, owner));
        Assert.Equal([before[0]], ledger.State.FortifiedCells[hex]);
        Assert.True(FortificationCombat.AbsorbHit(ledger, hex, owner));
        Assert.Empty(ledger.State.FortifiedCells[hex]);
        Assert.False(FortificationCombat.AbsorbHit(ledger, hex, owner));
        Assert.Equal(2, source.Draws);
        Assert.Equal(2, ledger.FortificationsLost[hex]);
        Assert.Equal([new FortificationReport(hex, owner, 2, 0)], FortificationCombat.Reports(ledger));
    }

    /// <summary>A unit that does not control the hex is never absorbed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second ledger case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No absorption and no draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANonControllerIsNeverAbsorbed()
    {
        (CombatLedger ledger, HexCell hex, _, ScriptedRandomSource source) = Start(0.5);
        Assert.False(FortificationCombat.AbsorbHit(ledger, hex, Owner.Of(new AgentWars.Core.Seats.SeatId(2))));
        Assert.False(FortificationCombat.AbsorbHit(ledger, hex, Owner.Neutral));
        Assert.Equal(0, source.Draws);
    }

    /// <summary>A hit that is absorbed is spent and the victim stays, and hits left over draw nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the casualty-order cases of taking hits.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With one fortified cell and three hits on two units, one hit is absorbed and both units are removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneAbsorbedHitStillRemovesBothVictims()
    {
        (CombatLedger ledger, HexCell hex, OrderFixture fixture, ScriptedRandomSource source) = Start(0.0);
        ledger.State = ledger.State with { FortifiedCells = ledger.State.FortifiedCells.SetItem(hex, [.. ledger.State.FortifiedCells[hex].Take(1)]) };
        (OrderFixture one, MatchUnit first) = fixture.WithOwn(hex, UnitType.Infantry, 71);
        (OrderFixture two, MatchUnit second) = one.WithOwn(hex, UnitType.Infantry, 72);
        ImmutableArray<MatchUnit> removed = FortificationCombat.TakeHits(ledger, [first, second], 3, new HitSource(hex, LossCause.Melee, null));
        Assert.Equal([first.Id, second.Id], removed.Select(unit => unit.Id));
        Assert.Equal(1, source.Draws);
        Assert.Empty(FortificationCombat.TakeHits(ledger, [], 5, new HitSource(hex, LossCause.Melee, null)));
        Assert.Equal(1, source.Draws);
    }

    /// <summary>Enemy fortified means another controller, Neutral included, and a fortified cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the enemy fortified test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for the attacker's own hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnemyFortifiedHexHasAnotherController()
    {
        (CombatLedger ledger, HexCell hex, _, _) = Start();
        Assert.False(FortificationCombat.IsEnemyFortified(ledger.State, hex, Owner.Of(OrderFixture.One)));
        Assert.True(FortificationCombat.IsEnemyFortified(ledger.State, hex, Owner.Of(new AgentWars.Core.Seats.SeatId(2))));
        MatchState neutral = ledger.State with { Control = ledger.State.Control.SetItem(hex, Owner.Neutral) };
        Assert.True(FortificationCombat.IsEnemyFortified(neutral, hex, Owner.Of(OrderFixture.One)));
        Assert.False(FortificationCombat.IsEnemyFortified(ledger.State, ledger.Map.Hexes.Keys.First(cell => cell != hex), Owner.Of(OrderFixture.One)));
    }

    /// <summary>Puts attackers of seat 2 on a hex and the given defenders of seat 1 in the fortified hex, and drops the fixture's own air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the ranged cases below, where seat 2 fires at a hex that seat 1 controls and has fortified.</para>
    /// <para>When to use: By the ranged cases.</para>
    /// <para>Expected outcome: The attackers, in creation order, and no airport at the hex, so that no defender can fire back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger to change.</param>
    /// <param name="hex">The fortified hex.</param>
    /// <param name="attackerHex">The hex the attackers stand in.</param>
    /// <param name="attackers">How many armored attackers of seat 2.</param>
    /// <param name="defenders">The defenders' types, belonging to seat 1.</param>
    private static List<MatchUnit> Arm(CombatLedger ledger, HexCell hex, HexCell attackerHex, int attackers, params UnitType[] defenders)
    {
        MatchState state = ledger.State;
        List<MatchUnit> units = [];
        for (int index = 0; index < defenders.Length; index++)
        {
            units.Add(MercenaryFixture.Unit(state, Owner.Of(OrderFixture.One), state.Seats[0].Code, defenders[index], hex, 71 + index));
        }

        List<MatchUnit> armor = [];
        for (int index = 0; index < attackers; index++)
        {
            armor.Add(MercenaryFixture.Unit(state, Owner.Of(new AgentWars.Core.Seats.SeatId(2)), state.Seats[1].Code, UnitType.Armor, attackerHex, 81 + index));
        }

        ledger.State = state with { Units = [.. units, .. armor], Infrastructure = state.Infrastructure.Remove(hex) };
        return armor;
    }

    /// <summary>Two absorbed ranged hits leave only the softest defender removed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ranged case of taking hits in casualty order, where three hits land on an air unit and an infantry unit and two are absorbed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the air unit is lost, to a ranged attack, and no attacker is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoAbsorbedRangedHitsLeaveOnlyTheSoftestDefenderRemoved()
    {
        (CombatLedger ledger, HexCell hex, _, _) = Start(0.0, 0.0, 0.0, 0.0, 0.0);
        List<MatchUnit> attackers = Arm(ledger, hex, hex, 3, UnitType.Air, UnitType.Infantry);
        RangedFire.Resolve(ledger, [.. attackers.Select(unit => new RangedAttack(unit.Id, hex))]);
        UnitLoss lost = Assert.Single(ledger.Losses);
        Assert.Equal(UnitType.Air, lost.Unit.Type);
        Assert.Equal(LossCause.RangedAttack, lost.Cause);
        Assert.Equal(4, ledger.State.Units.Length);
        Assert.Empty(ledger.State.FortifiedCells[hex]);
    }

    /// <summary>Ranged fire at a fortified hex that nobody defends strips one fortification and stops at zero.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the siege roll of the ranged phase. With one fortification left, the first hit strips it and the second attacker does not roll.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One die, no fortification left and no unit lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RangedFireAtAFortificationStripsOneAndStopsAtZero()
    {
        (CombatLedger ledger, HexCell hex, _, _) = Start(0.0, 0.0);
        ledger.State = ledger.State with { FortifiedCells = ledger.State.FortifiedCells.SetItem(hex, [.. ledger.State.FortifiedCells[hex].Take(1)]) };
        List<MatchUnit> attackers = Arm(ledger, hex, hex, 2);
        RangedFire.Resolve(ledger, [.. attackers.Select(unit => new RangedAttack(unit.Id, hex))]);
        Assert.Single(ledger.RangedDice);
        Assert.Empty(ledger.State.FortifiedCells[hex]);
        Assert.Empty(ledger.Losses);
    }

    /// <summary>A lone attacker in the next hex strips one fortification of an empty hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of ranged fire at an empty fortified hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One fortification is lost, the attacker is untouched and no unit is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RangedFireAtAnEmptyFortifiedHexStripsOneFortification()
    {
        (CombatLedger ledger, HexCell hex, OrderFixture fixture, _) = Start(0.0, 0.0);
        HexCell next = fixture.Map.Hexes.Keys.Order().First(cell => cell != hex && HexRange.IsWithin(hex, cell, 1));
        List<MatchUnit> attackers = Arm(ledger, hex, next, 1);
        RangedFire.Resolve(ledger, [new RangedAttack(attackers[0].Id, hex)]);
        Assert.Single(ledger.State.FortifiedCells[hex]);
        Assert.Equal(1, ledger.FortificationsLost[hex]);
        Assert.Empty(ledger.Losses);
        Assert.Single(ledger.State.Units);
    }

    /// <summary>A hit that a fortification absorbs in a fight of three sides removes nobody.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the multi-side case of the reference: the absorbed hit is used up and no other side takes it.</para>
    /// <para>When to use: After a change to melee or to absorbed hits.</para>
    /// <para>Expected outcome: One fortification is gone, every unit stays and one hit drew one victim and one cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAbsorbedHitBetweenThreeSidesRemovesNobody()
    {
        var scene = new CombatScene(3);
        HexCell cell = scene.Land(0);
        int[] order = [.. Enumerable.Range(1, 3).OrderBy(seat => OwnerTexts.Of(scene.State, scene.OwnerOf(seat)), StringComparer.Ordinal)];
        foreach (int seat in order)
        {
            scene.Place(seat, UnitType.Infantry, cell);
        }

        scene.Fortify(cell, order[1], 2);
        (CombatLedger ledger, ScriptedRandomSource source) = scene.Ledger(0.99, 0.99, 0.0, 0.99, 0.99, 0.0, 0.0);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Empty(ledger.Losses);
        Assert.Equal(3, ledger.State.Units.Length);
        Assert.Equal(1, ledger.FortificationsLost[cell]);
        Assert.Equal(2 + 3 + 2, source.Draws);
    }
}
