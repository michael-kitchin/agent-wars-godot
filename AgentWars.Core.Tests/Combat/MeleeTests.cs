using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks melee between two or more owners.</summary>
/// <remarks>
/// <para>Purpose: Ports the melee cases of the reference's combat resolution tests, its multi-side melee tests and its missile melee case, with seats in place of the reference's sides.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Owners are shuffled once, rolls come before hits, hits spread by the units left, and hexes left to a battle keep their units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MeleeTests
{
    /// <summary>A draw that shuffles nothing with any number of owners.</summary>
    /// <remarks>
    /// <para>Purpose: The shuffle swaps each place with itself.</para>
    /// <para>When to use: At the front of a script.</para>
    /// <para>Expected outcome: A number near 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Keep = 0.99;

    /// <summary>A draw that always gives a face of 1.</summary>
    /// <remarks>
    /// <para>Purpose: A hit.</para>
    /// <para>When to use: In the dice of a script.</para>
    /// <para>Expected outcome: 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Hit = 0.0;

    /// <summary>A draw that always gives a face of 20.</summary>
    /// <remarks>
    /// <para>Purpose: A miss.</para>
    /// <para>When to use: In the dice of a script.</para>
    /// <para>Expected outcome: A number near 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Miss = 0.99;

    /// <summary>Gives the seats' owners in the text order that the shuffle starts from.</summary>
    /// <remarks>
    /// <para>Purpose: With a shuffle that keeps the order, the first of these attacks.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The seat numbers in the order of their owner texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    /// <param name="seats">The seat numbers.</param>
    private static int[] InTextOrder(CombatScene scene, params int[] seats) =>
        [.. seats.OrderBy(seat => OwnerTexts.Of(scene.State, scene.OwnerOf(seat)), StringComparer.Ordinal)];

    /// <summary>Attacker hits land on the first side and that side hits back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first multi-side case with three seats of two units each.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first owner's two hits take the second owner's two units, and the second owner's one hit takes one unit of the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AttackerHitsLandOnTheFirstSideAndThatSideHitsBack()
    {
        var scene = new CombatScene(3);
        HexCell cell = scene.Land(0);
        int[] order = InTextOrder(scene, 1, 2, 3);
        Dictionary<int, MatchUnit[]> units = order.ToDictionary(seat => seat, seat => new[] { scene.Place(seat, UnitType.Infantry, cell), scene.Place(seat, UnitType.Infantry, cell) });
        (CombatLedger ledger, _) = scene.Ledger(Keep, Keep, Hit, Hit, Hit, Miss, Miss, Miss, Hit, Hit, Hit);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Equal([units[order[1]][0].Id, units[order[1]][1].Id, units[order[0]][0].Id], ledger.Losses.Select(loss => loss.Unit));
        Assert.DoesNotContain(ledger.Losses, loss => loss.Owner == scene.OwnerOf(order[2]));
        Assert.All(ledger.Losses, loss => Assert.Equal(LossCause.Melee, loss.Cause));
        Assert.Equal([scene.OwnerOf(order[0]), scene.OwnerOf(order[0]), scene.OwnerOf(order[1])], ledger.Losses.Select(loss => loss.By ?? scene.OwnerOf(0)));
    }

    /// <summary>A hit is weighted by how many units each other side has left.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second multi-side case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With one unit for the second owner and three for the third, a draw of one half picks the third owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHitIsWeightedByTheUnitsEachOtherSideHasLeft()
    {
        var scene = new CombatScene(3);
        HexCell cell = scene.Land(0);
        int[] order = InTextOrder(scene, 1, 2, 3);
        scene.Place(order[0], UnitType.Infantry, cell);
        scene.Place(order[1], UnitType.Infantry, cell);
        MatchUnit first = scene.Place(order[2], UnitType.Infantry, cell);
        scene.Place(order[2], UnitType.Infantry, cell);
        scene.Place(order[2], UnitType.Infantry, cell);
        (CombatLedger ledger, _) = scene.Ledger(Keep, Keep, Hit, Miss, Miss, Miss, Miss, 0.5);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Equal([first.Id], ledger.Losses.Select(loss => loss.Unit));
    }

    /// <summary>Hits left after every enemy unit is gone are lost, and draw nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third multi-side case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three hits take the two enemy units, and the third hit draws nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HitsLeftAfterEveryEnemyIsGoneAreLost()
    {
        var scene = new CombatScene(3);
        HexCell cell = scene.Land(0);
        int[] order = InTextOrder(scene, 1, 2, 3);
        for (int index = 0; index < 3; index++)
        {
            scene.Place(order[0], UnitType.Infantry, cell);
        }

        MatchUnit second = scene.Place(order[1], UnitType.Infantry, cell);
        MatchUnit third = scene.Place(order[2], UnitType.Infantry, cell);
        (CombatLedger ledger, ScriptedRandomSource source) = scene.Ledger(Keep, Keep, Hit, Hit, Hit, Miss, Miss, Hit, Hit);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Equal([second.Id, third.Id], ledger.Losses.Select(loss => loss.Unit));
        Assert.Equal(2 + 5 + 2, source.Draws);
    }

    /// <summary>Every unit rolls even when it is removed later.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the dice log case of the multi-side melee.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Six dice, an attack for each unit of the first owner and a defense for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryUnitRollsEvenWhenItIsRemovedLater()
    {
        var scene = new CombatScene(3);
        HexCell cell = scene.Land(0);
        foreach (int seat in InTextOrder(scene, 1, 2, 3))
        {
            scene.Place(seat, UnitType.Infantry, cell);
            scene.Place(seat, UnitType.Infantry, cell);
        }

        (CombatLedger ledger, _) = scene.Ledger(Keep, Keep, Hit, Hit, Hit, Miss, Miss, Miss, Hit, Hit, Hit);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Equal([DieRollKind.Melee, DieRollKind.Melee, DieRollKind.MeleeDefense, DieRollKind.MeleeDefense, DieRollKind.MeleeDefense, DieRollKind.MeleeDefense], ledger.MeleeDice.Select(roll => roll.Kind));
    }

    /// <summary>Two-sided melee labels attack and defense and records the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two-sided dice log case and the labelling case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The owner that the shuffle puts first rolls an attack, the other a defense, both at the hex, and a face of 9 hits nobody.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSidedMeleeLabelsAttackAndDefense()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(0);
        int[] order = InTextOrder(scene, 1, 2);
        scene.Place(order[0], UnitType.Infantry, cell);
        scene.Place(order[1], UnitType.Infantry, cell);
        double nine = (9 - 0.5) / 20;
        (CombatLedger ledger, _) = scene.Ledger(nine, nine, nine);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Empty(ledger.Losses);
        Assert.Equal([DieRollKind.Melee, DieRollKind.MeleeDefense], ledger.MeleeDice.Select(roll => roll.Kind));
        Assert.Equal([scene.OwnerOf(order[1]), scene.OwnerOf(order[0])], ledger.MeleeDice.Select(roll => roll.Owner ?? scene.OwnerOf(0)));
        Assert.All(ledger.MeleeDice, roll => Assert.Equal(cell, roll.Cell));
        Assert.All(ledger.MeleeDice, roll => Assert.Equal(9, roll.Face));
    }

    /// <summary>A missile rolls nothing, and the other defender falls first.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the missile melee case and the casualty order case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two dice, for the attacker and the infantry, and only the infantry is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileRollsNothingAndTheOtherDefenderFallsFirst()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(0);
        int[] order = InTextOrder(scene, 1, 2);
        scene.Place(order[0], UnitType.Infantry, cell);
        scene.Place(order[1], UnitType.Missile, cell);
        MatchUnit infantry = scene.Place(order[1], UnitType.Infantry, cell);
        (CombatLedger ledger, _) = scene.Ledger(Keep, Hit, Miss, Miss);
        Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Equal([UnitType.Infantry, UnitType.Infantry], ledger.MeleeDice.Select(roll => roll.Unit ?? UnitType.Missile));
        Assert.Equal([infantry.Id], ledger.Losses.Select(loss => loss.Unit));
    }

    /// <summary>A hex left to a battle keeps its units while the other hex fights.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the skip case of the melee phase, and shows that the shuffle still counts the owners of the skipped hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The skipped hex is untouched and not listed as fought. The shuffle draws once for each owner but the first, four owners in all, and the full run loses more units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexLeftToABattleKeepsItsUnitsButCountsInTheShuffle()
    {
        CombatScene Build()
        {
            var scene = new CombatScene(4);
            scene.Place(1, UnitType.Infantry, scene.Land(0));
            scene.Place(2, UnitType.Infantry, scene.Land(0));
            scene.Place(3, UnitType.Infantry, scene.Land(1));
            scene.Place(4, UnitType.Infantry, scene.Land(1));
            return scene;
        }

        CombatScene skipping = Build();
        HexCell battle = skipping.Land(0);
        (CombatLedger skipped, ScriptedRandomSource skippedSource) = skipping.Ledger(Keep, Keep, Keep, Hit, Hit, Hit, Hit, Hit);
        (HashSet<HexCell> fought, _) = Melee.Resolve(skipped, new HashSet<HexCell> { battle });
        Assert.DoesNotContain(battle, fought);
        Assert.Contains(skipping.Land(1), fought);
        Assert.Equal(3 + 2, skippedSource.Draws);
        Assert.Equal(2, skipped.State.Units.Count(unit => unit.Cell == battle));
        (CombatLedger full, _) = skipping.Ledger(Keep, Keep, Keep, Hit, Hit, Hit, Hit, Hit);
        Melee.Resolve(full, new HashSet<HexCell>());
        Assert.True(full.Losses.Count > skipped.Losses.Count);
    }

    /// <summary>Six seats in one hex resolve.</summary>
    /// <remarks>
    /// <para>Purpose: The port has no limit on the sides that meet in a hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Five draws for the shuffle, six dice with one attack, and one draw for each hit that finds a victim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsInOneHexResolve()
    {
        var scene = new CombatScene(6, "global");
        HexCell cell = scene.Land(0);
        for (int seat = 1; seat <= 6; seat++)
        {
            scene.Place(seat, UnitType.Infantry, cell);
        }

        (CombatLedger ledger, ScriptedRandomSource source) = scene.Ledger(Keep, Keep, Keep, Keep, Keep, Hit, Hit, Hit, Hit, Hit, Hit, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
        (HashSet<HexCell> fought, _) = Melee.Resolve(ledger, new HashSet<HexCell>());
        Assert.Contains(cell, fought);
        Assert.Equal(6, ledger.MeleeDice.Count);
        Assert.Single(ledger.MeleeDice, roll => roll.Kind == DieRollKind.Melee);
        Assert.True(ledger.Losses.Count >= 5);
        Assert.Equal(5 + 6 + ledger.Losses.Count, source.Draws);
        Assert.Equal(6 - ledger.Losses.Count, ledger.State.Units.Length);
    }
}
