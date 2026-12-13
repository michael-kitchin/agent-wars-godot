using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks sieges of fortified hexes.</summary>
/// <remarks>
/// <para>Purpose: Ports the siege cases of the reference's fortification tests and its siege ledger test.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: A lone owner's units strip fortifications one hit at a time, and nothing happens where melee took place or several owners share the hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SiegeTests
{
    /// <summary>Runs melee and then sieges on a ledger, as the turn does.</summary>
    /// <remarks>
    /// <para>Purpose: The two steps in order.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The hexes that were besieged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="battles">The hexes left to a battle.</param>
    private static List<HexCell> Run(CombatLedger ledger, HashSet<HexCell> battles)
    {
        (HashSet<HexCell> fought, HashSet<UnitId> fighters) = Melee.Resolve(ledger, battles);
        return Sieges.Resolve(ledger, fought, battles, fighters);
    }

    /// <summary>A siege keeps the defender until the last fortification falls.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the siege ledger case: one infantry unit that hits strips one fortification a turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: After the first turn one fortification is left and the controller is the reported owner. After the second none is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASiegeKeepsTheDefenderUntilTheLastFortificationFalls()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(0);
        scene.Fortify(cell, 2, 2);
        scene.Place(1, UnitType.Infantry, cell);
        (CombatLedger first, _) = scene.Ledger(0.0, 0.0);
        Assert.Equal([cell], Run(first, []));
        Assert.Single(first.State.FortifiedCells[cell]);
        FortificationReport report = Assert.Single(FortificationCombat.Reports(first));
        Assert.Equal(new FortificationReport(cell, scene.OwnerOf(2), 1, 1), report);
        (CombatLedger second, _) = new CombatScene(2).Ledger(0.0);
        second.State = first.State;
        Run(second, []);
        Assert.Empty(second.State.FortifiedCells[cell]);
        Assert.Equal(new FortificationReport(cell, scene.OwnerOf(2), 1, 0), Assert.Single(FortificationCombat.Reports(second)));
    }

    /// <summary>A siege strips one fortification and stops rolling.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strip-and-stop case, where two units stand against one fortification.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One die in all, because the second unit finds no fortification, and the hex is listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASiegeStripsOneFortificationAndStopsRolling()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(0);
        scene.Fortify(cell, 2, 1);
        scene.Place(1, UnitType.Infantry, cell);
        scene.Place(1, UnitType.Infantry, cell);
        (CombatLedger ledger, _) = scene.Ledger(0.0, 0.0);
        Assert.Equal([cell], Run(ledger, []));
        Assert.Single(ledger.MeleeDice);
        Assert.Empty(ledger.State.FortifiedCells[cell]);
    }

    /// <summary>A siege does nothing when two owners share the hex or the hex was left to a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of a shared hex and an excluded hex. A shared hex fights melee instead.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No fortification is lost, and the left hex rolls nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASiegeDoesNothingWhenOwnersShareTheHexOrItIsLeftToABattle()
    {
        var shared = new CombatScene(3);
        HexCell cell = shared.Land(0);
        shared.Fortify(cell, 3, 2);
        shared.Place(1, UnitType.Infantry, cell);
        shared.Place(2, UnitType.Infantry, cell);
        (CombatLedger melee, _) = shared.Ledger(0.99, 0.99, 0.99);
        Assert.Empty(Run(melee, []));
        Assert.Empty(melee.FortificationsLost);
        var alone = new CombatScene(2);
        HexCell lone = alone.Land(0);
        alone.Fortify(lone, 2, 2);
        alone.Place(1, UnitType.Infantry, lone);
        (CombatLedger left, ScriptedRandomSource source) = alone.Ledger(0.0, 0.0);
        Assert.Empty(Run(left, [lone]));
        Assert.Equal(0, source.Draws);
        Assert.Empty(left.FortificationsLost);
    }

    /// <summary>Melee between two attackers and a defender does not siege the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case where three units of two owners fight in a hex fortified by a third.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No fortification is stripped, because the hex fought.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MeleeBetweenTwoAttackersDoesNotSiegeTheHex()
    {
        var scene = new CombatScene(3);
        HexCell cell = scene.Land(0);
        scene.Fortify(cell, 3, 3);
        scene.Place(1, UnitType.Infantry, cell);
        scene.Place(1, UnitType.Infantry, cell);
        scene.Place(2, UnitType.Infantry, cell);
        (CombatLedger ledger, _) = scene.Ledger(0.0);
        Assert.Empty(Run(ledger, []));
        Assert.Empty(ledger.FortificationsLost);
        Assert.Equal(3, ledger.State.FortifiedCells[cell].Count);
    }

    /// <summary>One absorbed melee hit still removes both defenders when three hits land on two.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the melee case of fortified defenders, where the controller's fortification absorbs one hit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both defenders are lost and one fortification is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneAbsorbedMeleeHitStillRemovesBothDefenders()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(0);
        int attacker = string.CompareOrdinal(OwnerTexts.Of(scene.State, scene.OwnerOf(1)), OwnerTexts.Of(scene.State, scene.OwnerOf(2))) < 0 ? 1 : 2;
        int defender = 3 - attacker;
        scene.Fortify(cell, defender, 1);
        for (int index = 0; index < 3; index++)
        {
            scene.Place(attacker, UnitType.Infantry, cell);
        }

        scene.Place(defender, UnitType.Air, cell);
        scene.Place(defender, UnitType.Infantry, cell);
        (CombatLedger ledger, _) = scene.Ledger(0.99, 0.0, 0.0, 0.0, 0.99, 0.99, 0.0);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Equal(2, ledger.Losses.Count(loss => loss.Owner == scene.OwnerOf(defender)));
        Assert.Equal(0, ledger.Losses.Count(loss => loss.Owner == scene.OwnerOf(attacker)));
        Assert.Empty(ledger.State.FortifiedCells[cell]);
    }
}
