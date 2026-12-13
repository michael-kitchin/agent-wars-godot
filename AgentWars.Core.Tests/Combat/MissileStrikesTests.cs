using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks the resolution of missile launches.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's missile launch tests onto a small match.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: A face at or below the printed air attack destroys a feature, a spent missile is no loss, and a launch that fails its check draws nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MissileStrikesTests
{
    /// <summary>Builds a match with a seat 2 missile next to the home hex of seat 1, which holds an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The target is an intact hex with a city and an airport and an air unit based on it.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The ledger, the launch, the missile and the source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="faces">The faces the dice will show, one for each draw.</param>
    private static (CombatLedger Ledger, MissileLaunch Launch, MatchUnit Missile, ScriptedRandomSource Source) Start(params int[] faces)
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell target = fixture.Map.FeatureCells.Keys.Order().First(hex => CellFeatures.Count(fixture.Map, fixture.State, hex) is { UrbanCells: > 0, Airports: > 0 });
        HexCell from = HexGrid.Disk(target, 1).First(cell => cell != target && fixture.Map.Hexes.ContainsKey(cell));
        MatchUnit missile = MercenaryFixture.Unit(fixture.State, Owner.Of(new SeatId(2)), fixture.State.Seats[1].Code, UnitType.Missile, from, 71);
        MatchState state = fixture.State with { Units = [.. fixture.State.Units.Select(unit => unit.Id == fixture.Air.Id ? unit with { Cell = target } : unit), missile] };
        var source = new ScriptedRandomSource([.. faces.Select(face => (face - 0.5) / CombatValues.DieSides)]);
        return (new CombatLedger(fixture.Map, state, source), new MissileLaunch(missile.Id, target), missile, source);
    }

    /// <summary>Counts the features of a hex that are still standing.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the hex before and after.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The city, airport and seaport counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="hex">The hex.</param>
    private static HexInfrastructure Standing(CombatLedger ledger, HexCell hex) => CellFeatures.Count(ledger.Map, ledger.State, hex);

    /// <summary>A launch that rolls 1 clears every feature and the air unit based there.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that rolls 1.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No feature is left, the air unit and the missile are gone, and the missile is no loss.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchThatRollsOneClearsEveryFeatureAndTheBasedAir()
    {
        (CombatLedger ledger, MissileLaunch launch, MatchUnit missile, _) = Start(1);
        HexInfrastructure before = Standing(ledger, launch.Target);
        Assert.True(before.UrbanCells > 0 && before.Airports > 0);
        MissileStrikes.Resolve(ledger, [launch]);
        Assert.Equal(new HexInfrastructure(0, 0, 0), Standing(ledger, launch.Target));
        Assert.DoesNotContain(ledger.State.Units, unit => unit.Id == missile.Id || unit.Type == UnitType.Air && unit.Cell == launch.Target);
        MissileLaunchRecord record = Assert.Single(ledger.Launches);
        Assert.Equal(record.UrbanBefore, record.UrbanDestroyed);
        Assert.Equal(record.AirportsBefore, record.AirportsDestroyed);
        Assert.Equal(record.SeaportsBefore, record.SeaportsDestroyed);
        Assert.Equal(before.UrbanCells, ledger.State.Infrastructure.GetValueOrDefault(launch.Target).UrbanCells + record.UrbanDestroyed);
        Assert.Single(record.DestroyedAirUnits);
        Assert.Equal([UnitType.Air], ledger.Losses.Select(loss => loss.Unit.Type));
        Assert.DoesNotContain(ledger.Losses, loss => loss.Unit == missile.Id);
        Assert.Equal(record.AirportsDestroyed, ledger.InfrastructureLosses.Single(loss => loss.Type == StrikeTarget.Airport).Cells);
        Assert.Equal(1, ledger.InfrastructureLosses.Single(loss => loss.Type == StrikeTarget.Airport).AirUnits);
    }

    /// <summary>A launch that rolls 20 spends the missile and leaves the target alone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that rolls 20.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The features and the air unit stay, the missile is gone and the record shows no destruction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchThatRollsTwentyLeavesTheTargetIntact()
    {
        (CombatLedger ledger, MissileLaunch launch, _, _) = Start(20);
        HexInfrastructure before = Standing(ledger, launch.Target);
        MissileStrikes.Resolve(ledger, [launch]);
        Assert.Equal(before, Standing(ledger, launch.Target));
        Assert.Contains(ledger.State.Units, unit => unit.Type == UnitType.Air);
        Assert.DoesNotContain(ledger.State.Units, unit => unit.Type == UnitType.Missile);
        MissileLaunchRecord record = Assert.Single(ledger.Launches);
        Assert.Equal(0, record.UrbanDestroyed + record.AirportsDestroyed + record.SeaportsDestroyed + record.FortificationsDestroyed);
        Assert.Empty(record.DestroyedAirUnits);
        Assert.Empty(ledger.Losses);
    }

    /// <summary>The printed air attack is the highest face that destroys a feature.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases at the air attack and one above it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A 10 destroys everything, an 11 destroys nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAirAttackIsTheHighestFaceThatDestroys()
    {
        (CombatLedger hit, MissileLaunch launch, _, _) = Start(10);
        MissileStrikes.Resolve(hit, [launch]);
        Assert.Equal(new HexInfrastructure(0, 0, 0), Standing(hit, launch.Target));
        (CombatLedger miss, MissileLaunch other, _, _) = Start(11);
        HexInfrastructure before = Standing(miss, other.Target);
        MissileStrikes.Resolve(miss, [other]);
        Assert.Equal(before, Standing(miss, other.Target));
    }

    /// <summary>A launch beyond the missile's range changes nothing and draws nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the out-of-range case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The missile stays, no record is made and no die is rolled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchOutOfRangeChangesNothing()
    {
        (CombatLedger ledger, MissileLaunch launch, MatchUnit missile, ScriptedRandomSource source) = Start(1);
        int range = ledger.Map.Profile.Rules.MissileRangeHexes;
        HexCell far = ledger.Map.Hexes.Keys.First(cell => !HexRange.IsWithin(missile.Cell, cell, range));
        MissileStrikes.Resolve(ledger, [launch with { Target = far }]);
        Assert.Empty(ledger.Launches);
        Assert.Contains(ledger.State.Units, unit => unit.Id == missile.Id);
        Assert.Equal(0, source.Draws);
    }

    /// <summary>A fortified cell rolls once, loses only its fortification on a hit, and keeps its city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fortified cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A 1 strips the fortification and counts it. A 20 changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedCellLosesOnlyItsFortification()
    {
        (CombatLedger ledger, MissileLaunch launch, _, _) = Start(1);
        HexCell cell = CellFeatures.Of(ledger.Map, launch.Target).Order().First();
        ledger.State = ledger.State with { FortifiedCells = ledger.State.FortifiedCells.SetItem(launch.Target, [cell]) };
        MissileStrikes.Resolve(ledger, [launch]);
        Assert.Empty(ledger.State.FortifiedCells[launch.Target]);
        Assert.False(ledger.State.Rubble.ContainsKey(cell));
        MissileLaunchRecord record = Assert.Single(ledger.Launches);
        Assert.Equal((1, 1), (record.FortificationsBefore, record.FortificationsDestroyed));
        Assert.Equal(1, ledger.FortificationsLost[launch.Target]);

        (CombatLedger kept, MissileLaunch again, _, _) = Start(20);
        kept.State = kept.State with { FortifiedCells = kept.State.FortifiedCells.SetItem(again.Target, [cell]) };
        MissileStrikes.Resolve(kept, [again]);
        Assert.Equal([cell], kept.State.FortifiedCells[again.Target]);
        Assert.Equal(0, Assert.Single(kept.Launches).FortificationsDestroyed);
    }
}
