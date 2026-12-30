using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Tests what a combat hit does with step losses on.</summary>
/// <remarks>
/// <para>Purpose: Holds who takes a hit, when a hit destroys and what a damaged unit keeps.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Hits remove steps, and a unit falls only on its last one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepLossHitsTests
{
    /// <summary>A scene with step losses on.</summary>
    /// <param name="seats">The number of seats.</param>
    private static CombatScene Scene(int seats = 2)
    {
        var scene = new CombatScene(seats);
        scene.Change(state => state with { Settings = state.Settings with { StepLosses = true } });
        return scene;
    }

    /// <summary>The steps a unit has lost, read from the ledger.</summary>
    /// <param name="ledger">The ledger.</param>
    /// <param name="unit">The unit.</param>
    private static int Lost(CombatLedger ledger, MatchUnit unit) => ledger.State.Units.Single(row => row.Id == unit.Id).StepsLost;

    /// <summary>Takes hits on units in the order given, as a combat step does.</summary>
    /// <param name="ledger">The ledger.</param>
    /// <param name="hits">The number of hits.</param>
    /// <param name="units">The victims in casualty order.</param>
    private static ImmutableArray<MatchUnit> Hit(CombatLedger ledger, int hits, params MatchUnit[] units) =>
        FortificationCombat.TakeHits(ledger, units, hits, new HitSource(units[0].Cell, LossCause.Melee, null));

    /// <summary>Hits spread over the units of a type before any of them falls.</summary>
    [Fact]
    public void TwoInfantryAreBothDamagedBeforeEitherFalls()
    {
        CombatScene scene = Scene();
        HexCell cell = scene.Land(0);
        MatchUnit first = scene.Place(1, UnitType.Infantry, cell);
        MatchUnit second = scene.Place(1, UnitType.Infantry, cell);
        (CombatLedger ledger, _) = scene.Ledger(0.0);

        Assert.Empty(Hit(ledger, 2, first, second));
        Assert.Equal((1, 1), (Lost(ledger, first), Lost(ledger, second)));
        Assert.Empty(ledger.Losses);

        Assert.Equal([first.Id], Hit(ledger, 1, first, second).Select(unit => unit.Id));
        Assert.Equal(second.Id, Assert.Single(ledger.State.Units).Id);
    }

    /// <summary>The casualty order still picks the type.</summary>
    [Fact]
    public void InfantryTakeEveryHitBeforeArmor()
    {
        CombatScene scene = Scene();
        HexCell cell = scene.Land(0);
        MatchUnit infantry = scene.Place(1, UnitType.Infantry, cell);
        MatchUnit armor = scene.Place(1, UnitType.Armor, cell);
        (CombatLedger ledger, _) = scene.Ledger(0.0);

        Assert.Equal([infantry.Id], Hit(ledger, 3, infantry, armor).Select(unit => unit.Id));
        Assert.Equal(1, Lost(ledger, armor));
    }

    /// <summary>One armor takes three hits.</summary>
    [Fact]
    public void AnArmorFallsOnItsThirdHit()
    {
        CombatScene scene = Scene();
        MatchUnit armor = scene.Place(1, UnitType.Armor, scene.Land(0));
        (CombatLedger ledger, _) = scene.Ledger(0.0);

        Assert.Equal([armor.Id], Hit(ledger, 3, armor).Select(unit => unit.Id));
        Assert.Equal(2, ledger.Damage.Count);
        Assert.Equal(armor.Id, Assert.Single(ledger.Losses).Unit);
    }

    /// <summary>A fortification still takes a hit first.</summary>
    [Fact]
    public void AFortificationAbsorbsBeforeADamagedUnit()
    {
        CombatScene scene = Scene();
        HexCell cell = scene.Land(0);
        MatchUnit armor = scene.Place(1, UnitType.Armor, cell);
        scene.Fortify(cell, 1, 1);
        (CombatLedger ledger, _) = scene.Ledger(0.0);

        Hit(ledger, 2, armor);

        Assert.Equal(1, Lost(ledger, armor));
        Assert.Equal(1, ledger.FortificationsLost[cell]);
    }

    /// <summary>A damaged ship keeps its cargo, and a destroyed one loses it.</summary>
    [Fact]
    public void CargoIsLostOnlyWithItsCarrier()
    {
        CombatScene scene = Scene();
        HexCell cell = scene.Land(0);
        MatchUnit ship = scene.Place(1, UnitType.Naval, cell);
        MatchUnit passenger = scene.Place(1, UnitType.Infantry, cell);
        scene.SetCarrier(passenger.Id, ship.Id);
        (CombatLedger ledger, _) = scene.Ledger(0.0);

        Hit(ledger, 2, ship);
        CombatLosses.RemoveStrandedCargo(ledger);
        Assert.Equal(2, ledger.State.Units.Length);

        Hit(ledger, 1, ship);
        CombatLosses.RemoveStrandedCargo(ledger);
        Assert.Empty(ledger.State.Units);
        Assert.Equal(LossCause.CarrierLost, ledger.Losses[1].Cause);
    }

    /// <summary>A melee of three sides damages by the same rule.</summary>
    [Fact]
    public void AThreeSidedMeleeDamagesBeforeItDestroys()
    {
        CombatScene scene = Scene(3);
        HexCell cell = scene.Land(0);
        foreach (int seat in (int[])[1, 2, 3])
        {
            scene.Place(seat, UnitType.Infantry, cell);
        }

        (CombatLedger ledger, _) = scene.Ledger(0.99, 0.99, 0.0, 0.99, 0.99, 0.0);
        Melee.Resolve(ledger, new HashSet<HexCell>());

        Assert.Empty(ledger.Losses);
        Assert.Equal(1, ledger.State.Units.Sum(unit => unit.StepsLost));
        Assert.Equal(LossCause.Melee, Assert.Single(ledger.Damage).Cause);
    }

    /// <summary>An air strike's hit on a whole armor unit costs it one step.</summary>
    [Fact]
    public void AnAirStrikeDamagesAWholeArmor()
    {
        CombatScene scene = Scene();
        HexCell target = scene.Land(0);
        HexCell from = HexGrid.Disk(target, 1).First(cell => cell != target && scene.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role != HexRole.NeutralBorder);
        scene.Change(state => state with { Infrastructure = state.Infrastructure.SetItem(from, new HexInfrastructure(1, 1, 1)), Control = state.Control.SetItem(from, scene.OwnerOf(2)) });
        MatchUnit striker = scene.Place(2, UnitType.Air, from);
        MatchUnit armor = scene.Place(1, UnitType.Armor, target);
        (CombatLedger ledger, _) = scene.Ledger(0.0, 0.99);

        AirStrikes.Resolve(ledger, [new AirStrike(striker.Id, target, StrikeTarget.Units)]);

        Assert.Equal(1, Lost(ledger, armor));
        Assert.Empty(ledger.Losses);
    }
}
