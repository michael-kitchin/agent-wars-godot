using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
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
        ImmutableArray<MatchUnit> removed = FortificationCombat.TakeHits(ledger, [first, second], 3);
        Assert.Equal([first.Id, second.Id], removed.Select(unit => unit.Id));
        Assert.Equal(1, source.Draws);
        Assert.Empty(FortificationCombat.TakeHits(ledger, [], 5));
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
}
