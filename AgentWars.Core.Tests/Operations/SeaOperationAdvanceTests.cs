using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Operations.SeaOperationTestKit;
using static AgentWars.Core.Tests.Operations.StepScene;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the transit, assault and return rules of sea operations, ported from the reference's sea advance tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the unloading at the landing, the assault and the return.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaOperationAdvanceTests
{
    /// <summary>Tells whether no action touches a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Some cases prove that a unit is left alone.</para>
    /// <para>When to use: Called inside assertions.</para>
    /// <para>Expected outcome: True when no action names the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="actions">The actions the step returned.</param>
    /// <param name="unit">The unit's name.</param>
    private static bool Spares(IEnumerable<OperationAction> actions, string unit) => actions.All(action => action.Unit != Unit(unit));

    /// <summary>A ship at the landing unloads and the operation assaults.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Unload, march and defend actions, in the assault phase with no ships.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AShipAtTheLandingUnloadsAndTheOperationAssaults()
    {
        StepScene scene = new StepScene().Place(Beach, "inf-a", "ship-1").Carry("inf-a", "ship-1");

        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"]), scene.Facts());

        Assert.Equal(
            [OperationAction.Unload(Unit("inf-a")), OperationAction.March(Unit("inf-a"), Hex(City)), OperationAction.Defend(Unit("ship-1"), Hex(Beach))],
            step.Actions);
        Assert.Equal(OperationPhase.Assault, step.Next?.Phase);
        Assert.Equal([Unit("inf-a")], step.Next?.Units);
        Assert.Empty(step.Next!.Carriers);
    }

    /// <summary>Cargo defends when the landing hex is the objective.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An unload and two defends, with no march.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CargoDefendsWhenTheLandingHexIsTheObjective()
    {
        StepScene scene = new StepScene().Place(City, "inf-a", "ship-1").Carry("inf-a", "ship-1");

        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"], City), scene.Facts());

        Assert.Equal(
            [OperationAction.Unload(Unit("inf-a")), OperationAction.Defend(Unit("inf-a"), Hex(City)), OperationAction.Defend(Unit("ship-1"), Hex(City))],
            step.Actions);
    }

    /// <summary>Transit turns back when the objective is neither an enemy city nor ours.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A running step in the return phase.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TransitTurnsBackWhenTheObjectiveIsNeitherAnEnemyCityNorOurs()
    {
        StepScene scene = new StepScene().Place("sea", "inf-a", "ship-1").Carry("inf-a", "ship-1");
        scene.ObjectiveIsEnemyCity = false;

        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"]), scene.Facts());

        Assert.Equal(OperationPhase.Return, step.Next?.Phase);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
    }

    /// <summary>Transit is lost when the ship and its cargo are gone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A lost step with nothing released.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TransitIsLostWhenTheShipAndItsCargoAreGone()
    {
        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"]), new StepScene().Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Lost, step.Outcome);
        Assert.Empty(step.ReleasedIds);
    }

    /// <summary>A transit whose only cargo was released abandons and cancels the ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step that cancels the ship.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATransitWhoseOnlyCargoWasReleasedAbandonsAndCancelsTheShip()
    {
        StepScene scene = new StepScene().Place("sea", "inf-a", "ship-1").Carry("inf-a", "ship-1").Order("inf-a", StandingOrderType.Defend, "elsewhere");
        scene.Turn = 2;

        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"]), scene.Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal([OperationAction.Cancel(Unit("ship-1"))], step.Actions);
    }

    /// <summary>A transit whose only cargo is missing from the map is lost.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A lost step.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATransitWhoseOnlyCargoIsMissingFromTheMapIsLost()
    {
        StepScene scene = new StepScene().Place("sea", "ship-1");
        scene.Turn = 2;

        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"]), scene.Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Lost, step.Outcome);
    }

    /// <summary>One ship landing does not drop that cargo on the next tick.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The landed unit stays in the operation and is not released.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OneShipLandingDoesNotDropThatCargoOnTheNextTick()
    {
        StepScene firstScene = new StepScene().Place("sea", "inf-a", "inf-b", "ship-1", "ship-2").Place(Beach, "ship-1", "inf-a").Carry("inf-a", "ship-1").Carry("inf-b", "ship-2");

        OperationStep first = SeaOperationAdvance.Advance(Transit(["inf-a", "inf-b"], ["ship-1", "ship-2"]), firstScene.Facts());

        Assert.Equal(OperationPhase.Transit, first.Next?.Phase);
        Assert.Equal([Unit("inf-a"), Unit("inf-b")], first.Next?.Units);
        Assert.Equal([Unit("ship-2")], first.Next?.Carriers);
        Assert.Equal([OperationAction.Unload(Unit("inf-a")), OperationAction.March(Unit("inf-a"), Hex(City))], first.Actions.Where(action => action.Unit == Unit("inf-a")));

        StepScene secondScene = new StepScene().Place("sea", "inf-b", "ship-2").Place(Beach, "inf-a").Carry("inf-b", "ship-2").Order("inf-a", StandingOrderType.March, City);
        OperationStep second = SeaOperationAdvance.Advance(Transit(["inf-a", "inf-b"], ["ship-2"]) with { Units = first.Next!.Units, Carriers = first.Next.Carriers }, secondScene.Facts());

        Assert.Equal([Unit("inf-a"), Unit("inf-b")], second.Next?.Units);
        Assert.DoesNotContain(Unit("inf-a"), second.ReleasedIds);
    }

    /// <summary>A loaded ship with its own march releases itself and its cargo.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed releases and a running or abandoned step.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ALoadedShipWithItsOwnMarchReleasesItselfAndItsCargo()
    {
        StepScene scene = new StepScene().Place("sea", "inf-a", "inf-b", "ship-1", "ship-2").Carry("inf-a", "ship-1").Carry("inf-b", "ship-2").Order("ship-1", StandingOrderType.March, "elsewhere");
        scene.Turn = 2;

        OperationStep continued = SeaOperationAdvance.Advance(Transit(["inf-a", "inf-b"], ["ship-1", "ship-2"]), scene.Facts());

        Assert.Equal([Unit("inf-a"), Unit("ship-1")], continued.ReleasedIds);
        Assert.DoesNotContain(continued.Actions, action => action.Kind == OperationActionKind.Unload);
        Assert.True(Spares(continued.Actions, "ship-1"));
        Assert.True(Spares(continued.Actions, "inf-a"));
        Assert.Equal(OperationPhase.Transit, continued.Next?.Phase);
        Assert.Equal([Unit("ship-2")], continued.Next?.Carriers);
        Assert.Equal(OperationOutcome.Running, continued.Outcome);

        StepScene lastScene = new StepScene().Place("sea", "inf-a", "ship-1").Carry("inf-a", "ship-1").Order("ship-1", StandingOrderType.March, "elsewhere");
        lastScene.Turn = 2;
        OperationStep last = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"]), lastScene.Facts());

        Assert.Equal([Unit("inf-a"), Unit("ship-1")], last.ReleasedIds);
        Assert.Null(last.Next);
        Assert.Equal(OperationOutcome.Abandoned, last.Outcome);
        Assert.DoesNotContain(last.Actions, action => action.Kind == OperationActionKind.Unload);
    }

    /// <summary>An embarked unit with its own order is released and the ship unloads the rest.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One released unit and one unload.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnEmbarkedUnitWithItsOwnOrderIsReleasedAndTheShipUnloadsTheRest()
    {
        StepScene scene = new StepScene().Place(Beach, "inf-a", "inf-b", "ship-1").Carry("inf-a", "ship-1").Carry("inf-b", "ship-1").Order("inf-a", StandingOrderType.March, "elsewhere");
        scene.Turn = 2;

        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a", "inf-b"], ["ship-1"]), scene.Facts());

        Assert.Equal([Unit("inf-a")], step.ReleasedIds);
        Assert.Equal([OperationAction.Unload(Unit("inf-b"))], step.Actions.Where(action => action.Kind == OperationActionKind.Unload));
        Assert.Equal([Unit("inf-b")], step.Next?.Units);
    }

    /// <summary>An assault timeout ends with no new order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step with no actions.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AssaultTimeoutEndsWithNoNewOrder()
    {
        StepScene scene = new StepScene().Place("away", "inf-a");
        scene.Turn = 7;

        OperationStep step = SeaOperationAdvance.Advance(Operation(OperationPhase.Assault, ["inf-a"], []), scene.Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Empty(step.Actions);
    }

    /// <summary>An assault completes with a defend for a unit on the objective.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A completed step with one defend.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AssaultCompletesWithADefendForAUnitOnTheObjective()
    {
        StepScene scene = new StepScene().Place("away", "inf-a", "inf-b").Move("inf-a", City);
        scene.ObjectiveIsOwn = true;
        scene.ObjectiveIsEnemyCity = false;

        OperationStep step = SeaOperationAdvance.Advance(Operation(OperationPhase.Assault, ["inf-a", "inf-b"], []), scene.Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Completed, step.Outcome);
        Assert.Equal([OperationAction.Defend(Unit("inf-a"), Hex(City))], step.Actions);
    }

    /// <summary>Return unloads at the port and a long voyage home keeps running.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step at the port, and a running return at sea.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ReturnUnloadsAtThePortAndALongVoyageHomeKeepsRunning()
    {
        StepScene home = new StepScene().Place(Port, "inf-a", "ship-1").Carry("inf-a", "ship-1");
        Operation returning = Operation(OperationPhase.Return, ["inf-a"], ["ship-1"]) with { Landing = Hex(Beach) };

        OperationStep arrived = SeaOperationAdvance.Advance(returning, home.Facts());

        Assert.Equal(
            [OperationAction.Unload(Unit("inf-a")), OperationAction.Defend(Unit("inf-a"), Hex(Port)), OperationAction.Defend(Unit("ship-1"), Hex(Port))],
            arrived.Actions);
        Assert.Null(arrived.Next);
        Assert.Equal(OperationOutcome.Abandoned, arrived.Outcome);

        StepScene atSea = new StepScene().Place("sea", "inf-a", "ship-1").Carry("inf-a", "ship-1");
        atSea.Turn = 101;
        OperationStep sailing = SeaOperationAdvance.Advance(returning, atSea.Facts());

        Assert.Equal(OperationOutcome.Running, sailing.Outcome);
        Assert.Equal(OperationPhase.Return, sailing.Next?.Phase);
        Assert.Equal([Unit("ship-1")], sailing.Next?.Carriers);
        Assert.Equal([Unit("inf-a")], sailing.Next?.Units);
    }

    /// <summary>Turning back sails to the port chosen from the first ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The port is asked from the ship's hex, and the step marches the ship there.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TurningBackSailsToThePortChosenFromTheFirstShip()
    {
        List<HexCell> seen = [];
        StepScene scene = new StepScene().Place("sea", "inf-a", "ship-1").Carry("inf-a", "ship-1");
        scene.ChooseReturnPort = from =>
        {
            seen.Add(from);
            return Hex("home-2");
        };

        OperationStep step = SeaOperationAdvance.TurnBack(Transit(["inf-a"], ["ship-1"]), scene.Facts());

        Assert.Equal([Hex("sea")], seen);
        Assert.Equal(OperationPhase.Return, step.Next?.Phase);
        Assert.Equal(Hex("home-2"), step.Next?.Muster);
        Assert.Equal([OperationAction.March(Unit("ship-1"), Hex("home-2"))], step.Actions);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
    }

    /// <summary>Units already ashore leave a turned-back transit and defend where they stand.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ashore unit defends its hex and is not released later.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void UnitsAlreadyAshoreLeaveATurnedBackTransitAndDefendWhereTheyStand()
    {
        StepScene scene = new StepScene().Place("sea", "inf-a", "ship-1").Place(Beach, "inf-b").Carry("inf-a", "ship-1");
        scene.Turn = 2;
        scene.ObjectiveIsEnemyCity = false;

        OperationStep first = SeaOperationAdvance.Advance(Transit(["inf-a", "inf-b"], ["ship-1"]), scene.Facts());

        Assert.Equal([Unit("inf-a")], first.Next?.Units);
        Assert.Empty(first.ReleasedIds);
        Assert.Contains(OperationAction.Defend(Unit("inf-b"), Hex(Beach)), first.Actions);

        scene.Turn = 3;
        scene.Order("inf-b", StandingOrderType.Defend, Beach);
        OperationStep second = SeaOperationAdvance.Advance(first.Next!, scene.Facts());

        Assert.DoesNotContain(Unit("inf-b"), second.ReleasedIds);
    }
}
