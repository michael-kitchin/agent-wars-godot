using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Operations.StepScene;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the muster phase of sea operations, ported from the reference's muster tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the gathering, the loading, the timeouts and the releases.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaOperationMusterTests
{
    /// <summary>Turns unit names into ids.</summary>
    /// <remarks>
    /// <para>Purpose: Assertions compare against named units.</para>
    /// <para>When to use: Called in assertions.</para>
    /// <para>Expected outcome: The id of each name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The unit names.</param>
    private static IEnumerable<UnitId> Units(params string[] names) => names.Select(Unit);

    /// <summary>Advances a sea operation that is mustering.</summary>
    /// <remarks>
    /// <para>Purpose: Every muster case builds the operation and runs one step.</para>
    /// <para>When to use: Called by the cases.</para>
    /// <para>Expected outcome: The step the sea rules return for the scene's facts, after the optional change to the operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The ground units' names.</param>
    /// <param name="ships">The ships' names.</param>
    /// <param name="scene">The places and orders.</param>
    /// <param name="change">A change to the operation, or null.</param>
    private static OperationStep Muster(string[] units, string[] ships, StepScene scene, Func<Operation, Operation>? change = null)
    {
        Operation operation = Operation(OperationPhase.Muster, units, ships);
        return SeaOperationAdvance.Advance(change?.Invoke(operation) ?? operation, scene.Facts());
    }

    /// <summary>Muster with nobody at the port marches every unit and ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three marches to the port.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void MusterWithNobodyAtThePortMarchesEveryUnitAndShip()
    {
        StepScene scene = new StepScene().Place("away", "inf-a", "inf-b").Place("sea", "ship-1");

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Equal([OperationAction.March(Unit("inf-a"), Hex(Port)), OperationAction.March(Unit("inf-b"), Hex(Port)), OperationAction.March(Unit("ship-1"), Hex(Port))], step.Actions);
        Assert.Equal(OperationPhase.Muster, step.Next?.Phase);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
    }

    /// <summary>Muster skips a unit that already has the march it would assign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two marches.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void MusterSkipsAUnitThatAlreadyHasTheMarchItWouldAssign()
    {
        StepScene scene = new StepScene().Place("away", "inf-a", "inf-b").Place("sea", "ship-1").Order("inf-a", StandingOrderType.March, Port);

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Equal([OperationAction.March(Unit("inf-b"), Hex(Port)), OperationAction.March(Unit("ship-1"), Hex(Port))], step.Actions);
    }

    /// <summary>A complete muster loads two infantry and sails.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Cancel and embark for each, then a march for the ship, and a transit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACompleteMusterLoadsTwoInfantryAndSails()
    {
        StepScene scene = new StepScene().Place(Port, "inf-a", "inf-b", "ship-1");

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Equal(
            [
                OperationAction.Cancel(Unit("inf-a")), OperationAction.Embark(Unit("inf-a"), Unit("ship-1")),
                OperationAction.Cancel(Unit("inf-b")), OperationAction.Embark(Unit("inf-b"), Unit("ship-1")),
                OperationAction.March(Unit("ship-1"), Hex(Beach)),
            ],
            step.Actions);
        Assert.Equal(OperationPhase.Transit, step.Next?.Phase);
        Assert.Equal(Hex(Beach), step.Next?.Landing);
        Assert.Equal([Unit("inf-a"), Unit("inf-b")], step.Next?.Units);
        Assert.Equal([Unit("ship-1")], step.Next?.Carriers);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
    }

    /// <summary>Six infantry names.</summary>
    /// <remarks>
    /// <para>Purpose: The waiting and timeout cases need a force of six.</para>
    /// <para>When to use: Passed to the scene and the operation.</para>
    /// <para>Expected outcome: <c>inf-a</c> to <c>inf-f</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Six = ["inf-a", "inf-b", "inf-c", "inf-d", "inf-e", "inf-f"];

    /// <summary>A muster waits while a needed ship is still at sea.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A running muster that marches the second ship and embarks nobody.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterWaitsWhileANeededShipIsStillAtSea()
    {
        StepScene scene = new StepScene().Place(Port, [.. Six, "ship-1"]).Place("sea", "ship-2");

        OperationStep step = Muster(Six, ["ship-1", "ship-2"], scene);

        Assert.Equal(OperationPhase.Muster, step.Next?.Phase);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
        Assert.Contains(OperationAction.March(Unit("ship-2"), Hex(Port)), step.Actions);
        Assert.DoesNotContain(step.Actions, action => action.Kind == OperationActionKind.Embark);
    }

    /// <summary>A muster sails once every needed ship is at the port.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Four on the first ship, two on the second.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterSailsOnceEveryNeededShipIsAtThePort()
    {
        StepScene scene = new StepScene().Place(Port, [.. Six, "ship-1", "ship-2"]);

        OperationStep step = Muster(Six, ["ship-1", "ship-2"], scene);

        Assert.Equal(OperationPhase.Transit, step.Next?.Phase);
        Assert.Equal(Six.Select(Unit), step.Next?.Units);
        Assert.Equal([Unit("ship-1"), Unit("ship-2")], step.Next?.Carriers);
        OperationAction[] embarks = [.. step.Actions.Where(action => action.Kind == OperationActionKind.Embark)];
        Assert.Equal(Units("inf-a", "inf-b", "inf-c", "inf-d"), embarks.Where(action => action.Carrier == Unit("ship-1")).Select(action => action.Unit));
        Assert.Equal(Units("inf-e", "inf-f"), embarks.Where(action => action.Carrier == Unit("ship-2")).Select(action => action.Unit));
    }

    /// <summary>A complete muster with no landing is abandoned and does not embark.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step that cancels every unit and ship.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACompleteMusterWithNoLandingIsAbandonedAndDoesNotEmbark()
    {
        StepScene scene = new StepScene().Place(Port, "inf-a", "inf-b", "ship-1");
        scene.ChooseLanding = (_, _) => null;

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal([OperationAction.Cancel(Unit("inf-a")), OperationAction.Cancel(Unit("inf-b")), OperationAction.Cancel(Unit("ship-1"))], step.Actions);
    }

    /// <summary>Muster timeout abandons a raid with one arrival of two.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step for the timeout.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void MusterTimeoutAbandonsARaidWithOneArrivalOfTwo()
    {
        StepScene scene = new StepScene().Place("away", "inf-b").Place(Port, "inf-a", "ship-1");
        scene.Turn = 11;

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal("muster-timeout", step.Reason);
    }

    /// <summary>Muster timeout sails a raid that carries three of four.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A transit with the three present and a cancel for the fourth.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void MusterTimeoutSailsARaidThatCarriesThreeOfFour()
    {
        StepScene scene = new StepScene().Place("away", "inf-d").Place(Port, "inf-a", "inf-b", "inf-c", "ship-1");
        scene.Turn = 11;

        OperationStep step = Muster(["inf-a", "inf-b", "inf-c", "inf-d"], ["ship-1"], scene);

        Assert.Equal(OperationPhase.Transit, step.Next?.Phase);
        Assert.Equal(Units("inf-a", "inf-b", "inf-c"), step.Next?.Units);
        Assert.Equal([OperationAction.Cancel(Unit("inf-d"))], step.Actions.Where(action => action.Unit == Unit("inf-d")));
    }

    /// <summary>Muster timeout abandons a raid that carries two of four.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void MusterTimeoutAbandonsARaidThatCarriesTwoOfFour()
    {
        StepScene scene = new StepScene().Place("away", "inf-c", "inf-d").Place(Port, "inf-a", "inf-b", "ship-1");
        scene.Turn = 11;

        OperationStep step = Muster(["inf-a", "inf-b", "inf-c", "inf-d"], ["ship-1"], scene);

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
    }

    /// <summary>A campaign lift at the muster timeout needs its minimum.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACampaignLiftAtTheMusterTimeoutNeedsItsMinimum()
    {
        StepScene scene = new StepScene().Place(Port, "inf-a", "inf-b", "inf-c", "ship-1").Place("away", "inf-d");
        scene.Turn = 11;

        OperationStep step = Muster(["inf-a", "inf-b", "inf-c", "inf-d"], ["ship-1"], scene, operation => operation with { Purpose = OperationPurpose.Campaign, MinGroundUnits = 4 });

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
    }

    /// <summary>A launch tick replaces an order the unit already had.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No release, both units kept and a march for the unit that had another order.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ALaunchTickReplacesAnOrderTheUnitAlreadyHad()
    {
        StepScene scene = new StepScene().Place("away", "inf-a", "inf-b", "ship-1").Order("inf-a", StandingOrderType.March, "elsewhere");

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Empty(step.ReleasedIds);
        Assert.Equal([Unit("inf-a"), Unit("inf-b")], step.Next?.Units);
        Assert.Equal([OperationAction.March(Unit("inf-a"), Hex(Port))], step.Actions.Where(action => action.Unit == Unit("inf-a")));
    }

    /// <summary>A ground unit marched somewhere else is released with no action.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One release, and the other unit kept.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AGroundUnitMarchedSomewhereElseIsReleasedWithNoAction()
    {
        StepScene scene = new StepScene().Place("away", "inf-a", "inf-b", "ship-1").Order("inf-a", StandingOrderType.March, "elsewhere");
        scene.Turn = 2;

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Equal([Unit("inf-a")], step.ReleasedIds);
        Assert.DoesNotContain(step.Actions, action => action.Unit == Unit("inf-a"));
        Assert.Equal([Unit("inf-b")], step.Next?.Units);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
    }

    /// <summary>A muster whose only ship is gone from the map ends as lost.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A lost step with the reason muster-empty.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterWhoseOnlyShipIsGoneFromTheMapEndsAsLost()
    {
        StepScene scene = new StepScene().Place("away", "inf-a", "inf-b");
        scene.Turn = 3;

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Lost, step.Outcome);
        Assert.Equal("muster-empty", step.Reason);
    }

    /// <summary>A muster whose only ship the commander took out ends as abandoned.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step that releases the ship.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterWhoseOnlyShipTheCommanderTookOutEndsAsAbandoned()
    {
        StepScene scene = new StepScene().Place("away", "inf-a", "inf-b", "ship-1").Order("ship-1", StandingOrderType.March, "elsewhere");
        scene.Turn = 3;

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal("muster-empty", step.Reason);
        Assert.Equal([Unit("ship-1")], step.ReleasedIds);
    }

    /// <summary>A muster with its ship taken out is abandoned even when a ground unit was also lost.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterWithItsShipTakenOutIsAbandonedEvenWhenAGroundUnitWasAlsoLost()
    {
        StepScene scene = new StepScene().Place("away", "inf-b", "ship-1").Order("ship-1", StandingOrderType.March, "elsewhere");
        scene.Turn = 3;

        OperationStep step = Muster(["inf-a", "inf-b"], ["ship-1"], scene);

        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
    }
}
