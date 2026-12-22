using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Operations.SeaOperationTestKit;
using static AgentWars.Core.Tests.Operations.StepScene;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the sail watch and the stalls of sea operations in transit and return, ported from the reference's sea advance tests.</summary>
/// <remarks>
/// <para>Purpose: Proves that a stalled transit tries another landing or turns back, and that a stalled return unloads where it may.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaOperationStalledTransitTests
{
    /// <summary>Builds a scene with infantry aboard a ship on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The stall cases start from cargo on a ship at a place and turn.</para>
    /// <para>When to use: Called by the stall cases.</para>
    /// <para>Expected outcome: A scene with <c>inf-a</c> aboard <c>ship-1</c> on the hex, on the turn, after the optional change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex the ship is on.</param>
    /// <param name="turn">The turn of the facts.</param>
    /// <param name="change">A change to apply to the scene, or null.</param>
    private static StepScene Aboard(string hex, int turn, Action<StepScene>? change = null)
    {
        StepScene scene = new StepScene().Place(hex, "inf-a", "ship-1").Carry("inf-a", "ship-1");
        scene.Turn = turn;
        change?.Invoke(scene);
        return scene;
    }

    /// <summary>Makes the sail watch of <c>ship-1</c> on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The expected watch is written the way the step stores it.</para>
    /// <para>When to use: Called in assertions.</para>
    /// <para>Expected outcome: A watch keyed on the ship and hex, since the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex's name.</param>
    /// <param name="since">The turn the ship was first seen there.</param>
    private static SailWatch Watch(string hex, int since) => new(Unit("ship-1") + "@" + Hex(hex), since);

    /// <summary>A sailing transit stores where its ships stand.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A sail watch on the ships' hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASailingTransitStoresWhereItsShipsStand()
    {
        OperationStep step = SeaOperationAdvance.Advance(Transit(["inf-a"], ["ship-1"]), Aboard(Port, 2).Facts());

        Assert.Equal(OperationPhase.Transit, step.Next?.Phase);
        Assert.Equal(Watch(Port, 2), step.Next?.SailWatch);
        Assert.Equal("transit-sail", step.Reason);
    }

    /// <summary>A stalled transit tries one other landing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A relanding with the new hex and no watch.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AStalledTransitTriesOneOtherLanding()
    {
        Operation stalled = Transit(["inf-a"], ["ship-1"]) with { SailWatch = Watch(Port, 2) };

        OperationStep step = SeaOperationAdvance.Advance(stalled, Aboard(Port, 5, scene => scene.ChooseLanding = (_, exclude) => exclude == Hex(Beach) ? Hex("beach-2") : Hex(Beach)).Facts());

        Assert.Equal("transit-relanding", step.Reason);
        Assert.Equal(Hex("beach-2"), step.Next?.Landing);
        Assert.True(step.Next?.LandingRepicked);
        Assert.Null(step.Next?.SailWatch);
        Assert.Equal([OperationAction.March(Unit("ship-1"), Hex("beach-2"))], step.Actions);
    }

    /// <summary>A transit that stalls again turns back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A return with no watch and no repick.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATransitThatStallsAgainTurnsBack()
    {
        Operation stalled = Transit(["inf-a"], ["ship-1"], "beach-2") with { LandingRepicked = true, SailWatch = Watch(Port, 2) };

        OperationStep step = SeaOperationAdvance.Advance(stalled, Aboard(Port, 5).Facts());

        Assert.Equal("transit-stalled", step.Reason);
        Assert.Equal(OperationPhase.Return, step.Next?.Phase);
        Assert.Null(step.Next?.SailWatch);
        Assert.False(step.Next?.LandingRepicked);
    }

    /// <summary>A stalled transit with no other landing turns back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A return.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AStalledTransitWithNoOtherLandingTurnsBack()
    {
        Operation stalled = Transit(["inf-a"], ["ship-1"]) with { SailWatch = Watch(Port, 2) };

        OperationStep step = SeaOperationAdvance.Advance(stalled, Aboard(Port, 5, scene => scene.ChooseLanding = (_, _) => null).Facts());

        Assert.Equal("transit-stalled", step.Reason);
        Assert.Equal(OperationPhase.Return, step.Next?.Phase);
    }

    /// <summary>A stalled return unloads where it may and ends as abandoned.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step that unloads and defends.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AStalledReturnUnloadsWhereItMayAndEndsAsAbandoned()
    {
        Operation stalled = Operation(OperationPhase.Return, ["inf-a"], ["ship-1"]) with { Muster = Hex("home"), SailWatch = Watch(Port, 2) };

        OperationStep step = SeaOperationAdvance.Advance(stalled, Aboard(Port, 5, scene => scene.UnloadLegalAt = _ => true).Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal("return-stalled", step.Reason);
        Assert.Equal(
            [OperationAction.Unload(Unit("inf-a")), OperationAction.Defend(Unit("inf-a"), Hex(Port)), OperationAction.Defend(Unit("ship-1"), Hex(Port))],
            step.Actions);
    }

    /// <summary>A stalled return where unloading is not legal keeps the cargo aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the ship defends.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AStalledReturnWhereUnloadingIsNotLegalKeepsTheCargoAboard()
    {
        Operation stalled = Operation(OperationPhase.Return, ["inf-a"], ["ship-1"]) with { Muster = Hex("home"), SailWatch = Watch(Port, 2) };

        OperationStep step = SeaOperationAdvance.Advance(stalled, Aboard(Port, 5, scene => scene.UnloadLegalAt = _ => false).Facts());

        Assert.Equal("return-stalled", step.Reason);
        Assert.Equal([OperationAction.Defend(Unit("ship-1"), Hex(Port))], step.Actions);
    }

    /// <summary>A moving return keeps sailing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A new watch on the new hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMovingReturnKeepsSailing()
    {
        Operation moving = Operation(OperationPhase.Return, ["inf-a"], ["ship-1"]) with { Muster = Hex("home"), SailWatch = Watch(Port, 2) };

        OperationStep step = SeaOperationAdvance.Advance(moving, Aboard("sea-2", 5).Facts());

        Assert.Equal("return-sail", step.Reason);
        Assert.Equal(Watch("sea-2", 5), step.Next?.SailWatch);
    }
}
