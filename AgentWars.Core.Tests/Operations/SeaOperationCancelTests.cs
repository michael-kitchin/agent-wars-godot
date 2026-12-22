using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Operations.SeaOperationTestKit;
using static AgentWars.Core.Tests.Operations.StepScene;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the releases and cancels of sea operations, ported from the reference's sea advance tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the launch tick releases, the release of a loaded ship, and the cancel of each phase.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaOperationCancelTests
{
    /// <summary>Turns unit ids into text.</summary>
    /// <remarks>
    /// <para>Purpose: Assertions compare the ids the step returned with the named units.</para>
    /// <para>When to use: Called with the units of an outcome.</para>
    /// <para>Expected outcome: The text of each id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The ids.</param>
    private static string[] Ids(IEnumerable<UnitId> ids) => [.. ids.Select(id => id.ToString())];

    /// <summary>Turns unit names into the text of their ids.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the expected side of an assertion on the ids a step returned.</para>
    /// <para>When to use: Called in assertions.</para>
    /// <para>Expected outcome: The text of the id of each name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The unit names.</param>
    private static string[] Ids(params string[] names) => [.. names.Select(name => Unit(name).ToString())];

    /// <summary>On the launch tick the advance keeps a re-ordered unit but the reply release takes it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No release by the advance, and the re-ordered unit by the release.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OnTheLaunchTickTheAdvanceKeepsAReOrderedUnitButTheReplyReleaseTakesIt()
    {
        StepScene scene = new StepScene().Place("inland", "inf-a", "inf-b", "ship-1")
            .Order("inf-a", StandingOrderType.March, "elsewhere").Order("inf-b", StandingOrderType.March, Port).Order("ship-1", StandingOrderType.March, Port);
        scene.Turn = 3;
        Operation launched = Operation(OperationPhase.Muster, ["inf-a", "inf-b"], ["ship-1"]) with { LaunchedTurn = 3, PhaseTurn = 3 };

        Assert.Empty(SeaOperationAdvance.Advance(launched, scene.Facts()).ReleasedIds);
        Assert.Equal([Unit("inf-a")], SeaOperationAdvance.ReleasedIds(launched, scene.Facts()));
    }

    /// <summary>Releasing a loaded ship releases its cargo.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both the ship and the cargo.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ReleasingALoadedShipReleasesItsCargo()
    {
        StepScene scene = new StepScene().Place(Port, "inf-a", "ship-1").Carry("inf-a", "ship-1").Order("ship-1", StandingOrderType.Defend, Port);

        ImmutableArray<UnitId> released = SeaOperationAdvance.ReleasedIds(Transit(["inf-a"], ["ship-1"]), scene.Facts());

        Assert.Equal(Ids("inf-a", "ship-1").Order(StringComparer.Ordinal), Ids(released).Order(StringComparer.Ordinal));
    }

    /// <summary>Cancelling a muster frees every unit and ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step that cancels each.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CancellingAMusterFreesEveryUnitAndShip()
    {
        OperationStep step = SeaOperationAdvance.Cancel(Operation(OperationPhase.Muster, ["inf-a"], ["ship-1"]), new StepScene().Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal([OperationAction.Cancel(Unit("inf-a")), OperationAction.Cancel(Unit("ship-1"))], step.Actions);
    }

    /// <summary>Cancelling a transit turns the ships back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A return with the chosen port.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CancellingATransitTurnsTheShipsBack()
    {
        StepScene scene = new StepScene().Place("sea", "inf-a", "ship-1").Carry("inf-a", "ship-1");
        scene.ChooseReturnPort = _ => Hex("home-2");

        OperationStep step = SeaOperationAdvance.Cancel(Transit(["inf-a"], ["ship-1"]), scene.Facts());

        Assert.Equal(OperationPhase.Return, step.Next?.Phase);
        Assert.Equal(Hex("home-2"), step.Next?.Muster);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
        Assert.Equal([OperationAction.March(Unit("ship-1"), Hex("home-2"))], step.Actions);
    }

    /// <summary>Cancelling an assault ends it without a new order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step with no actions.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CancellingAnAssaultEndsItWithoutANewOrder()
    {
        OperationStep step = SeaOperationAdvance.Cancel(Operation(OperationPhase.Assault, ["inf-a"], []), new StepScene().Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Empty(step.Actions);
    }

    /// <summary>Cancelling a return leaves the operation.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same operation, running.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CancellingAReturnLeavesTheOperation()
    {
        Operation stored = Operation(OperationPhase.Return, ["inf-a"], ["ship-1"]);

        OperationStep step = SeaOperationAdvance.Cancel(stored, new StepScene().Facts());

        Assert.Same(stored, step.Next);
        Assert.Equal(OperationOutcome.Running, step.Outcome);
        Assert.Equal("already returning", step.Reason);
        Assert.Empty(step.Actions);
    }
}
