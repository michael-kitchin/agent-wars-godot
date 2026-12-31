using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Service;

/// <summary>What one resolved strategic turn adds to the service records.</summary>
public sealed class ServiceTrackerTests
{
    /// <summary>Applies the tracker to the scene's state as it is, with the ledger filled by the given edit.</summary>
    private static MatchState Apply(CombatScene scene, Action<CombatLedger>? fill = null, MatchState? start = null, params ControlChange[] changes)
    {
        CombatLedger ledger = scene.Ledger().Ledger;
        fill?.Invoke(ledger);
        return ServiceTracker.Apply(scene.Map, start ?? scene.State, ledger, [.. changes]);
    }

    /// <summary>Fights count once a turn, and fire without return fire is no fight under fire.</summary>
    [Fact]
    public void FightsCountOnceATurn()
    {
        var scene = new CombatScene(2);
        MatchUnit unit = scene.Place(1, UnitType.Naval, scene.Land(20));
        scene.Change(state => Apply(scene, ledger =>
        {
            ledger.NoteFight(unit.Id, false);
            ledger.NoteFight(unit.Id, false);
        }));

        Assert.Equal((1, 0), (ServiceLookup.Of(scene.State, unit.Id).Fights, ServiceLookup.Of(scene.State, unit.Id).FightsUnderFire));

        for (int turn = 2; turn <= 10; turn++)
        {
            scene.Change(state => state with { TurnNumber = turn });
            scene.Change(state => Apply(scene, ledger => ledger.NoteFight(unit.Id, false)));
        }

        Assert.Equal((10, 0), (ServiceLookup.Of(scene.State, unit.Id).Fights, ServiceLookup.Of(scene.State, unit.Id).FightsUnderFire));
        scene.Change(state => Apply(scene, ledger => ledger.NoteFight(unit.Id, true)));
        Assert.Equal((10, 1), (ServiceLookup.Of(scene.State, unit.Id).Fights, ServiceLookup.Of(scene.State, unit.Id).FightsUnderFire));
    }

    /// <summary>Each living killer gains a kill, cargo lost with its carrier gives none, a hit that leaves a unit alive is one hit taken, and the lost unit's record goes.</summary>
    [Fact]
    public void KillsAndHitsGoToTheRightUnits()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(20);
        MatchUnit[] attackers = [.. Enumerable.Range(0, 3).Select(_ => scene.Place(1, UnitType.Infantry, cell))];
        MatchUnit victim = scene.Place(2, UnitType.Armor, cell);
        MatchUnit cargo = scene.Place(2, UnitType.Infantry, cell);
        MatchUnit hurt = scene.Place(2, UnitType.Armor, cell);
        ImmutableArray<UnitId> killers = [.. attackers.Select(unit => unit.Id)];
        scene.Change(state => state with { ServiceRecords = state.ServiceRecords.Add(victim.Id, new ServiceRecord { Fights = 3 }) });
        MatchState start = scene.State;
        scene.Change(state => state with { Units = [.. state.Units.Where(unit => unit.Id != victim.Id && unit.Id != cargo.Id)] });

        MatchState after = Apply(
            scene,
            ledger =>
            {
                ledger.Losses.Add(new UnitLoss(victim.Id, victim.Owner, cell, LossCause.Melee, attackers[0].Owner));
                ledger.Losses.Add(new UnitLoss(cargo.Id, cargo.Owner, cell, LossCause.CarrierLost, attackers[0].Owner));
                ledger.KillersOf[victim.Id] = killers;
                ledger.KillersOf[cargo.Id] = killers;
                ledger.Damage.Add(new UnitDamage(hurt.Id, hurt.Owner, cell, LossCause.Melee, attackers[0].Owner));
            },
            start);

        Assert.All(attackers, unit => Assert.Equal(1, ServiceLookup.Of(after, unit.Id).Kills));
        Assert.Equal(1, ServiceLookup.Of(after, hurt.Id).HitsTaken);
        Assert.False(after.ServiceRecords.ContainsKey(victim.Id));
    }

    /// <summary>Out four hexes and back keeps a farthest distance of four.</summary>
    [Fact]
    public void FarthestKeepsItsLargestValue()
    {
        var scene = new CombatScene(2);
        HexCell home = scene.Land(20);
        MatchUnit unit = scene.Place(1, UnitType.Infantry, home);
        HexCell away = HexGrid.Disk(home, 4).First(cell => HexLines.Distance(home, cell) == 4);
        HexCell origin = unit.Origin.StrategicCell;
        scene.Change(state => state with { Units = [unit with { Origin = unit.Origin with { StrategicCell = home } }] });

        scene.Change(state => state with { Units = [state.Units[0] with { Cell = away }] });
        scene.Change(_ => Apply(scene));
        scene.Change(state => state with { Units = [state.Units[0] with { Cell = home }] });
        scene.Change(_ => Apply(scene));

        Assert.Equal(4, ServiceLookup.Of(scene.State, unit.Id).Farthest);
    }

    /// <summary>A ship gains the units that it lands on another hex, whether they board or land in planning or in the resolution.</summary>
    [Fact]
    public void AShipCountsTheUnitsItLands()
    {
        var scene = new CombatScene(2);
        HexCell from = scene.Land(20);
        HexCell to = scene.Land(30);
        MatchUnit ship = scene.Place(1, UnitType.Naval, from);
        MatchUnit first = scene.Place(1, UnitType.Infantry, from);
        MatchUnit second = scene.Place(1, UnitType.Infantry, from);
        scene.SetCarrier(first.Id, ship.Id);
        scene.SetCarrier(second.Id, ship.Id);
        scene.Change(_ => Apply(scene));
        Assert.Equal(new Boarding(ship.Id, from), ServiceLookup.Of(scene.State, first.Id).Aboard);

        // The ship sails and one unit lands in the resolution. The other was put ashore in planning, on the hex it boarded at.
        scene.Change(state => state with { Units = [.. state.Units.Select(unit => unit.Id == second.Id ? unit with { Carrier = null } : unit)] });
        MatchState start = scene.State;
        scene.Change(state => state with { Units = [.. state.Units.Select(unit => unit.Id == second.Id ? unit : unit with { Cell = to, Carrier = null })] });
        scene.Change(_ => Apply(scene, start: start));

        Assert.Equal(1, ServiceLookup.Of(scene.State, ship.Id).UnitsLanded);
        Assert.Null(ServiceLookup.Of(scene.State, first.Id).Aboard);
        Assert.Null(ServiceLookup.Of(scene.State, second.Id).Aboard);
    }

    /// <summary>A strike and a drop are a sortie each, razed cells add up, and a unit that drops counts it.</summary>
    [Fact]
    public void FlightsCityCellsAndDropsCount()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(20);
        MatchUnit plane = scene.Place(1, UnitType.Air, cell);
        MatchUnit infantry = scene.Place(1, UnitType.Infantry, cell);

        MatchState after = Apply(scene, ledger =>
        {
            ledger.Flights.Add(new FlightRecord { Unit = plane.Id, Owner = plane.Owner, From = cell, To = cell, Returns = true, Landed = [], AttackDie = 0, Aboard = [] });
            ledger.Flights.Add(new FlightRecord { Unit = plane.Id, Owner = plane.Owner, From = cell, To = cell, Returns = true, Landed = [infantry.Id], AttackDie = null, Aboard = [infantry.Id] });
            ledger.Drops.Add(new AirDropRecord(plane.Id, plane.Owner, cell, cell, true, [infantry.Id]));
            ledger.StrikeCityCells.Add((plane.Id, cell, 3));
        });

        Assert.Equal((2, 3), (ServiceLookup.Of(after, plane.Id).Sorties, ServiceLookup.Of(after, plane.Id).CityCellsDestroyed));
        Assert.Equal(1, ServiceLookup.Of(after, infantry.Id).Drops);
    }

    /// <summary>A city taken by its side gives each soldier there the honor once, newest first.</summary>
    [Fact]
    public void ATakenCityGivesItsHonorOnce()
    {
        var scene = new CombatScene(2);
        HexCell[] cities = [.. scene.Map.Hexes.Keys.Order().Where(hex => CityHexNames.NameOf(scene.Map, hex) is not null).Take(2)];
        MatchUnit unit = scene.Place(1, UnitType.Infantry, cities[0]);

        scene.Change(_ => Apply(scene, changes: new ControlChange(cities[0], scene.OwnerOf(2), unit.Owner)));
        scene.Change(_ => Apply(scene, changes: new ControlChange(cities[0], scene.OwnerOf(2), unit.Owner)));
        scene.Change(state => state with { Units = [state.Units[0] with { Cell = cities[1] }] });
        scene.Change(_ => Apply(scene, changes: new ControlChange(cities[1], scene.OwnerOf(2), unit.Owner)));

        Assert.Equal([cities[1], cities[0]], ServiceLookup.Of(scene.State, unit.Id).Honors);
    }

    /// <summary>A hex left to a battle marks its units with the turn, a missile there gets no record, and the next turn clears the mark.</summary>
    [Fact]
    public void APendingBattleIsMarkedForOneTurn()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(20);
        MatchUnit unit = scene.Place(1, UnitType.Infantry, cell);
        MatchUnit missile = scene.Place(1, UnitType.Missile, cell);

        scene.Change(_ => Apply(scene, ledger => ledger.LeftToBattle.Add(cell)));
        Assert.Equal(scene.State.TurnNumber, ServiceLookup.Of(scene.State, unit.Id).BattleTurn);
        Assert.False(scene.State.ServiceRecords.ContainsKey(missile.Id));
        scene.Change(_ => Apply(scene));
        Assert.False(scene.State.ServiceRecords.ContainsKey(unit.Id));
    }

    /// <summary>The end of a turn drops the record of a unit that is gone and keeps the others.</summary>
    [Fact]
    public void TheEndOfATurnDropsTheRecordsOfUnitsThatAreGone()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(20);
        MatchUnit kept = scene.Place(1, UnitType.Infantry, cell);
        MatchUnit gone = scene.Place(2, UnitType.Infantry, cell);
        scene.Change(state => state with
        {
            ServiceRecords = state.ServiceRecords.Add(kept.Id, new ServiceRecord { Fights = 1 }).Add(gone.Id, new ServiceRecord { Fights = 2 }),
        });
        MatchState unchanged = ServiceTracker.Prune(scene.State);
        scene.Change(state => state with { Units = [.. state.Units.Where(unit => unit.Id != gone.Id)] });

        MatchState pruned = ServiceTracker.Prune(scene.State);

        Assert.Same(pruned, ServiceTracker.Prune(pruned));
        Assert.Equal(2, unchanged.ServiceRecords.Count);
        Assert.Equal([kept.Id], pruned.ServiceRecords.Keys);
    }
}
