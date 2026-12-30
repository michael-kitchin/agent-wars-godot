using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Tests aircraft with step losses on.</summary>
/// <remarks>
/// <para>Purpose: Holds what anti-air and counter-fire do to an air unit, and what a drop does when its carrier survives.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each hit costs the aircraft one step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepLossAirTests
{
    /// <summary>A draw that always hits.</summary>
    private const double Hit = 0.0;

    /// <summary>A draw that always misses.</summary>
    private const double Miss = 0.99;

    /// <summary>A scene with step losses on, a base of seat 2 and a target hex next to it with a city.</summary>
    /// <param name="stepsLost">The steps the aircraft has already lost.</param>
    private static (CombatScene Scene, MatchUnit Aircraft, HexCell Target) Start(int stepsLost = 0)
    {
        var scene = new CombatScene(2);
        HexCell target = scene.Land(0);
        HexCell from = HexGrid.Disk(target, 1).First(cell => cell != target && scene.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role != HexRole.NeutralBorder);
        scene.Change(state => state with
        {
            Settings = state.Settings with { StepLosses = true },
            Control = state.Control.SetItem(from, scene.OwnerOf(2)),
            Infrastructure = state.Infrastructure.SetItem(from, new HexInfrastructure(1, 1, 1)).SetItem(target, new HexInfrastructure(1, 0, 0)),
        });
        MatchUnit aircraft = scene.Place(2, UnitType.Air, from);
        scene.Change(state => state with { Units = [.. state.Units.Select(unit => unit.Id == aircraft.Id ? unit with { StepsLost = stepsLost } : unit)] });
        return (scene, aircraft, target);
    }

    /// <summary>The steps the aircraft has lost, or null when it is gone.</summary>
    /// <param name="ledger">The ledger.</param>
    /// <param name="aircraft">The aircraft.</param>
    private static int? Lost(CombatLedger ledger, MatchUnit aircraft) => ledger.State.Units.FirstOrDefault(unit => unit.Id == aircraft.Id)?.StepsLost;

    /// <summary>Two anti-air hits destroy a whole aircraft, and one damages it.</summary>
    /// <param name="second">The second defender's draw.</param>
    /// <param name="expected">The steps lost after the strike, or -1 when destroyed.</param>
    [Theory]
    [InlineData(Hit, -1)]
    [InlineData(Miss, 1)]
    public void EveryDefenderRollsAtAWholeAircraft(double second, int expected)
    {
        (CombatScene scene, MatchUnit aircraft, HexCell target) = Start();
        scene.Place(1, UnitType.Armor, target);
        scene.Place(1, UnitType.Armor, target);
        (CombatLedger ledger, _) = scene.Ledger(Miss, Hit, second);

        AirStrikes.Resolve(ledger, [new AirStrike(aircraft.Id, target, StrikeTarget.Units)]);

        Assert.Equal(expected < 0 ? null : expected, Lost(ledger, aircraft));
        Assert.Equal(expected >= 0, Assert.Single(ledger.Flights).Returns);
    }

    /// <summary>One hit destroys a damaged aircraft.</summary>
    [Fact]
    public void ADamagedAircraftFallsToOneAntiAirHit()
    {
        (CombatScene scene, MatchUnit aircraft, HexCell target) = Start(1);
        scene.Place(1, UnitType.Armor, target);
        (CombatLedger ledger, _) = scene.Ledger(Miss, Hit);

        AirStrikes.Resolve(ledger, [new AirStrike(aircraft.Id, target, StrikeTarget.Units)]);

        Assert.Null(Lost(ledger, aircraft));
        Assert.Equal(LossCause.AntiAir, Assert.Single(ledger.Losses).Cause);
    }

    /// <summary>City counter-fire costs one step.</summary>
    /// <param name="stepsLost">The steps lost before.</param>
    /// <param name="expected">The steps lost after, or -1 when destroyed.</param>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, -1)]
    public void CounterFireCostsOneStep(int stepsLost, int expected)
    {
        (CombatScene scene, MatchUnit aircraft, HexCell target) = Start(stepsLost);
        (CombatLedger ledger, _) = scene.Ledger(Miss, Hit);

        AirStrikes.Resolve(ledger, [new AirStrike(aircraft.Id, target, StrikeTarget.Urban)]);

        Assert.Equal(expected < 0 ? null : expected, Lost(ledger, aircraft));
    }

    /// <summary>A carrier that survives lands its infantry whole and stays damaged, and a destroyed one loses them.</summary>
    /// <param name="stepsLost">The steps the carrier had lost before the drop.</param>
    /// <param name="survives">Whether it survives the one hit.</param>
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void ADropFollowsItsCarrier(int stepsLost, bool survives)
    {
        (CombatScene scene, MatchUnit aircraft, HexCell target) = Start(stepsLost);
        MatchUnit passenger = scene.Place(2, UnitType.Infantry, aircraft.Cell);
        scene.SetCarrier(passenger.Id, aircraft.Id);
        scene.Place(1, UnitType.Armor, target);
        (CombatLedger ledger, _) = scene.Ledger(Hit);

        AirDrops.Resolve(ledger, [new AirDropOrder(aircraft.Id, target)]);

        Assert.Equal(survives, Assert.Single(ledger.Drops).ReturnsToBase);
        if (survives)
        {
            Assert.Equal(1, Lost(ledger, aircraft));
            Assert.Equal(target, ledger.State.Units.Single(unit => unit.Id == passenger.Id).Cell);
        }
        else
        {
            Assert.Contains(ledger.Losses, loss => loss.Unit == passenger.Id && loss.Cause == LossCause.DropLost);
        }
    }
}
