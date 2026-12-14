using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Operations.StepScene;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the air drop phases, ported from the reference's air advance tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the mustering, the loading, the drop, the assault, the cancels and the routing of the step by method.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirOperationAdvanceTests
{
    /// <summary>The name of the airport hex.</summary>
    /// <remarks>
    /// <para>Purpose: The airport is both the muster hex and the landing hex of the cases.</para>
    /// <para>When to use: Passed to the step scene as a hex name.</para>
    /// <para>Expected outcome: The text <c>airport</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Airport = "airport";
    /// <summary>The name of a hex away from the airport.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the infantry a place that is not on the muster.</para>
    /// <para>When to use: The default infantry hex of <see cref="Scene"/>.</para>
    /// <para>Expected outcome: The text <c>other</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Other = "other";

    /// <summary>Makes an air operation that musters and lands at the airport.</summary>
    /// <remarks>
    /// <para>Purpose: Every case starts from an air operation of one carrier, <c>air-1</c>, with the airport as muster and landing.</para>
    /// <para>When to use: Called to build the operation that the step advances.</para>
    /// <para>Expected outcome: An air operation in the given phase whose units default to <c>inf-a</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="phase">The phase to start in.</param>
    /// <param name="units">The names of the infantry, or null for <c>inf-a</c>.</param>
    private static Operation Drop(OperationPhase phase = OperationPhase.Muster, string[]? units = null) =>
        Operation(phase, units ?? ["inf-a"], ["air-1"], OperationMethod.Air) with { Muster = Hex(Airport), Landing = Hex(Airport) };

    /// <summary>Builds the places and orders that the air cases share.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the carrier on the airport under a defend order and the infantry on a hex the case chooses.</para>
    /// <para>When to use: Called to build the facts the step reads.</para>
    /// <para>Expected outcome: A scene with <c>air-1</c> defending the airport and <c>inf-a</c> on the given hex, on the given turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="infantryHex">The name of the hex the infantry stands on.</param>
    /// <param name="turn">The turn of the facts.</param>
    private static StepScene Scene(string infantryHex = Other, int turn = 1)
    {
        StepScene scene = new StepScene().Place(Airport, "air-1").Place(infantryHex, "inf-a").Order("air-1", StandingOrderType.Defend, Airport);
        scene.Turn = turn;
        return scene;
    }

    /// <summary>Tells whether the actions order a unit to defend a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Several cases look for one defend action among many.</para>
    /// <para>When to use: Called inside assertions.</para>
    /// <para>Expected outcome: True when a defend action names both the unit and the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="actions">The actions the step returned.</param>
    /// <param name="unit">The unit's name.</param>
    /// <param name="hex">The hex's name.</param>
    private static bool Defends(IEnumerable<OperationAction> actions, string unit, string hex) =>
        actions.Any(action => action.Kind == OperationActionKind.Defend && action.Unit == Unit(unit) && action.Hex == Hex(hex));

    /// <summary>A carrier defending its airport gets hold-fire and the infantry marches.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A running muster with a hold fire and a march.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACarrierDefendingItsAirportGetsHoldFireAndTheInfantryMarches()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(), Scene().Facts());

        Assert.Equal(OperationOutcome.Running, step.Outcome);
        Assert.Equal(OperationPhase.Muster, step.Next?.Phase);
        Assert.Contains(OperationAction.HoldFire(Unit("air-1")), step.Actions);
        Assert.Contains(OperationAction.March(Unit("inf-a"), Hex(Airport)), step.Actions);
    }

    /// <summary>The launch tick keeps an infantry order that is not on the muster.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A running muster that still marches the infantry.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheLaunchTickKeepsAnInfantryOrderThatIsNotOnTheMuster()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(), Scene().Order("inf-a", StandingOrderType.Defend, Other).Facts());

        Assert.Equal(OperationOutcome.Running, step.Outcome);
        Assert.Contains(OperationAction.March(Unit("inf-a"), Hex(Airport)), step.Actions);
    }

    /// <summary>A later tick abandons when the infantry order is not on the muster.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step that releases the infantry.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ALaterTickAbandonsWhenTheInfantryOrderIsNotOnTheMuster()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(), Scene(turn: 2).Order("inf-a", StandingOrderType.Defend, Other).Facts());

        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal([Unit("inf-a")], step.ReleasedIds);
    }

    /// <summary>Infantry already on the airport embarks and the phase becomes transit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A transit with an embark.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void InfantryAlreadyOnTheAirportEmbarksAndThePhaseBecomesTransit()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(), Scene(Airport).Facts());

        Assert.Equal(OperationPhase.Transit, step.Next?.Phase);
        Assert.Contains(OperationAction.Embark(Unit("inf-a"), Unit("air-1")), step.Actions);
    }

    /// <summary>A carrier that left the airport ends and defends on its new hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step that defends the carrier on its hex and cancels the infantry.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACarrierThatLeftTheAirportEndsAndDefendsOnItsNewHex()
    {
        StepScene scene = new StepScene().Place(Other, "air-1", "inf-a");

        OperationStep step = AirOperationAdvance.Advance(Drop(), scene.Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.True(Defends(step.Actions, "air-1", Other));
        Assert.Contains(OperationAction.Cancel(Unit("inf-a")), step.Actions);
    }

    /// <summary>Transit with the infantry still aboard and a legal city returns no action.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No actions and a transit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TransitWithTheInfantryStillAboardAndALegalCityReturnsNoAction()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Transit), Scene().Carry("inf-a", "air-1").Facts());

        Assert.Empty(step.Actions);
        Assert.Equal(OperationPhase.Transit, step.Next?.Phase);
    }

    /// <summary>Infantry on an enemy objective enters assault without defending the carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An assault with a defend for the infantry only.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void InfantryOnAnEnemyObjectiveEntersAssaultWithoutDefendingTheCarrier()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Transit), Scene(City).Facts());

        Assert.Equal(OperationPhase.Assault, step.Next?.Phase);
        Assert.True(Defends(step.Actions, "inf-a", City));
        Assert.DoesNotContain(step.Actions, action => action.Unit == Unit("air-1"));
    }

    /// <summary>Infantry on an objective the seat already holds completes the operation.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A completed step that defends the carrier.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void InfantryOnAnObjectiveTheSeatAlreadyHoldsCompletesTheOperation()
    {
        StepScene scene = Scene(City);
        scene.ObjectiveIsOwn = true;
        scene.ObjectiveIsEnemyCity = false;

        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Transit), scene.Facts());

        Assert.Null(step.Next);
        Assert.Equal(OperationOutcome.Completed, step.Outcome);
        Assert.True(Defends(step.Actions, "air-1", Airport));
    }

    /// <summary>A transit timeout unloads the infantry and defends both units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step with an unload and two defends.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATransitTimeoutUnloadsTheInfantryAndDefendsBothUnits()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Transit), Scene(turn: 1 + OperationRules.AirTransitTimeoutTurns).Carry("inf-a", "air-1").Facts());

        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Contains(OperationAction.Unload(Unit("inf-a")), step.Actions);
        Assert.True(Defends(step.Actions, "inf-a", Airport));
        Assert.True(Defends(step.Actions, "air-1", Airport));
    }

    /// <summary>An assault the seat already owns completes and defends the carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A completed step.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAssaultTheSeatAlreadyOwnsCompletesAndDefendsTheCarrier()
    {
        StepScene scene = Scene(City);
        scene.ObjectiveIsOwn = true;

        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Assault), scene.Facts());

        Assert.Equal(OperationOutcome.Completed, step.Outcome);
        Assert.True(Defends(step.Actions, "air-1", Airport));
    }

    /// <summary>An assault timeout defends the carrier and leaves the infantry order alone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step with only the carrier's defend.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAssaultTimeoutDefendsTheCarrierAndLeavesTheInfantryOrderAlone()
    {
        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Assault), Scene(City, 1 + OperationRules.AssaultTimeoutTurns).Facts());

        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.DoesNotContain(step.Actions, action => action.Unit == Unit("inf-a"));
        Assert.True(Defends(step.Actions, "air-1", Airport));
    }

    /// <summary>Cancel from muster and transit leaves nobody aboard and defends the carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step in each phase.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CancelFromMusterAndTransitLeavesNobodyAboardAndDefendsTheCarrier()
    {
        OperationStep muster = AirOperationAdvance.Cancel(Drop(), Scene().Facts());

        Assert.Equal(OperationOutcome.Abandoned, muster.Outcome);
        Assert.Contains(OperationAction.Cancel(Unit("inf-a")), muster.Actions);
        Assert.True(Defends(muster.Actions, "air-1", Airport));

        OperationStep transit = AirOperationAdvance.Cancel(Drop(OperationPhase.Transit), Scene().Carry("inf-a", "air-1").Facts());

        Assert.Contains(OperationAction.Unload(Unit("inf-a")), transit.Actions);
        Assert.True(Defends(transit.Actions, "air-1", Airport));
    }

    /// <summary>A missing carrier ends lost and does not unload.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A lost step with no unload.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMissingCarrierEndsLostAndDoesNotUnload()
    {
        StepScene scene = new StepScene().Place(City, "inf-a").Carry("inf-a", "air-1");

        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Transit), scene.Facts());

        Assert.Equal(OperationOutcome.Lost, step.Outcome);
        Assert.DoesNotContain(step.Actions, action => action.Kind == OperationActionKind.Unload);
    }

    /// <summary>The step of an operation goes to the rules of its method.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A carrier-missing step for air and another reason for sea.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheStepOfAnOperationGoesToTheRulesOfItsMethod()
    {
        OperationStep air = OperationAdvance.Advance(Drop(), new StepScene().Facts());
        OperationStep sea = OperationAdvance.Advance(Drop(units: []) with { Method = OperationMethod.Sea, Carriers = [] }, Scene().Facts());

        Assert.Equal("carrier-missing", air.Reason);
        Assert.NotEqual("carrier-missing", sea.Reason);
    }

    /// <summary>A two-infantry air muster marches the infantry that is not yet at the airport.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One march and no embark.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATwoInfantryAirMusterMarchesTheInfantryThatIsNotYetAtTheAirport()
    {
        StepScene scene = new StepScene().Place(Airport, "air-1", "inf-a").Place(Other, "inf-b");

        OperationStep step = AirOperationAdvance.Advance(Drop(units: ["inf-a", "inf-b"]), scene.Facts());

        Assert.Equal([Unit("inf-b")], step.Actions.Where(action => action.Kind == OperationActionKind.March).Select(action => action.Unit));
        Assert.DoesNotContain(step.Actions, action => action.Kind == OperationActionKind.Embark);
        Assert.Equal(OperationPhase.Muster, step.Next?.Phase);
    }

    /// <summary>A two-infantry air muster loads both and enters transit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed actions and a transit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATwoInfantryAirMusterLoadsBothAndEntersTransit()
    {
        StepScene scene = new StepScene().Place(Airport, "air-1", "inf-a", "inf-b");

        OperationStep step = AirOperationAdvance.Advance(Drop(units: ["inf-a", "inf-b"]), scene.Facts());

        Assert.Equal(
            [OperationAction.HoldFire(Unit("air-1")), OperationAction.Cancel(Unit("inf-a")), OperationAction.Embark(Unit("inf-a"), Unit("air-1")), OperationAction.Cancel(Unit("inf-b")), OperationAction.Embark(Unit("inf-b"), Unit("air-1"))],
            step.Actions);
        Assert.Equal(OperationPhase.Transit, step.Next?.Phase);
        Assert.Equal([Unit("inf-a"), Unit("inf-b")], step.Next?.Units);
    }

    /// <summary>An air muster goes on with the infantry left when one is gone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A running muster with the first infantry.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAirMusterGoesOnWithTheInfantryLeftWhenOneIsGone()
    {
        StepScene scene = new StepScene().Place(Airport, "air-1").Place(Other, "inf-a");

        OperationStep step = AirOperationAdvance.Advance(Drop(units: ["inf-a", "inf-b"]), scene.Facts());

        Assert.Equal(OperationOutcome.Running, step.Outcome);
        Assert.Equal([Unit("inf-a")], step.Next?.Units);
    }

    /// <summary>An air muster releases infantry given its own order and keeps the other.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One release and the other infantry kept.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAirMusterReleasesInfantryGivenItsOwnOrderAndKeepsTheOther()
    {
        StepScene scene = new StepScene().Place(Airport, "air-1").Place(Other, "inf-a", "inf-b").Order("air-1", StandingOrderType.HoldFire, Airport).Order("inf-a", StandingOrderType.March, "elsewhere");
        scene.Turn = 2;

        OperationStep step = AirOperationAdvance.Advance(Drop(units: ["inf-a", "inf-b"]) with { LaunchedTurn = 0 }, scene.Facts());

        Assert.Equal([Unit("inf-a")], step.ReleasedIds);
        Assert.Equal([Unit("inf-b")], step.Next?.Units);
        Assert.DoesNotContain(step.Actions, action => action.Unit == Unit("inf-a"));
    }

    /// <summary>A two-infantry transit that dropped both assaults with both.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An assault with both defending.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATwoInfantryTransitThatDroppedBothAssaultsWithBoth()
    {
        StepScene scene = new StepScene().Place(Airport, "air-1").Place(City, "inf-a", "inf-b");

        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Transit, ["inf-a", "inf-b"]), scene.Facts());

        Assert.Equal(OperationPhase.Assault, step.Next?.Phase);
        Assert.Equal([Unit("inf-a"), Unit("inf-b")], step.Next?.Units);
        Assert.True(Defends(step.Actions, "inf-a", City));
        Assert.True(Defends(step.Actions, "inf-b", City));
    }

    /// <summary>A two-infantry transit past its timeout unloads both.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An abandoned step with two unloads and two defends.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATwoInfantryTransitPastItsTimeoutUnloadsBoth()
    {
        StepScene scene = new StepScene().Place(Airport, "air-1", "inf-a", "inf-b").Carry("inf-a", "air-1").Carry("inf-b", "air-1");
        scene.Turn = 1 + OperationRules.AirTransitTimeoutTurns;

        OperationStep step = AirOperationAdvance.Advance(Drop(OperationPhase.Transit, ["inf-a", "inf-b"]), scene.Facts());

        Assert.Equal(OperationOutcome.Abandoned, step.Outcome);
        Assert.Equal([Unit("inf-a"), Unit("inf-b")], step.Actions.Where(action => action.Kind == OperationActionKind.Unload).Select(action => action.Unit));
        Assert.True(Defends(step.Actions, "inf-a", Airport));
        Assert.True(Defends(step.Actions, "inf-b", Airport));
    }

    /// <summary>Cancelling a two-infantry air muster cancels both marches.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two cancels and no next operation.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CancellingATwoInfantryAirMusterCancelsBothMarches()
    {
        StepScene scene = new StepScene().Place(Airport, "air-1").Place(Other, "inf-a", "inf-b");

        OperationStep step = AirOperationAdvance.Cancel(Drop(units: ["inf-a", "inf-b"]), scene.Facts());

        Assert.Equal([Unit("inf-a"), Unit("inf-b")], step.Actions.Where(action => action.Kind == OperationActionKind.CancelOrder).Select(action => action.Unit));
        Assert.Null(step.Next);
    }
}
