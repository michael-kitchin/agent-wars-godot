using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Steps a sea operation through its phases.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seaOperationAdvance.ts</c>: it first drops the units that were given another order, then runs the rule of the phase, and it turns an operation back when its objective is gone, its transit times out or its ships are stuck.</para>
/// <para>When to use: By <see cref="OperationAdvance"/>.</para>
/// <para>Expected outcome: Static rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeaOperationAdvance
{
    private sealed record Remaining(ImmutableArray<UnitId> Units, ImmutableArray<UnitId> Carriers, ImmutableArray<UnitId> Released);

    private sealed record Allowed(StandingOrderType Type, HexCell Hex);

    /// <summary>Advances a sea operation by one step.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>advanceSeaOperation</c>.</para>
    /// <para>When to use: Once for each stored sea operation, each turn.</para>
    /// <para>Expected outcome: The step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static OperationStep Advance(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(facts);
        GameLog.Debug("Advancing sea operation {0} in {1}", operation.Id, operation.Phase);
        Remaining force = RemainingForce(operation, facts, true);
        ImmutableArray<UnitId> units = DropUncarried(operation, facts, force);
        return operation.Phase switch
        {
            OperationPhase.Muster => SeaOperationMuster.Advance(operation, facts, units, force.Carriers, force.Released),
            OperationPhase.Transit => AdvanceTransit(operation, facts, units, force.Carriers, force.Released),
            OperationPhase.Assault => AdvanceAssault(operation, facts, units, force.Carriers, force.Released),
            _ => SeaOperationReturn.Advance(operation, facts, units, force.Carriers, force.Released),
        };
    }

    /// <summary>Lists the units of an operation that were given another order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>seaOperationReleasedIds</c>, which does not give a force launched this turn the benefit of its launch tick.</para>
    /// <para>When to use: When a reply's orders are checked against the operations.</para>
    /// <para>Expected outcome: The released troops and ships.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static ImmutableArray<UnitId> ReleasedIds(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(facts);
        return RemainingForce(operation, facts, false).Released;
    }

    /// <summary>Cancels a sea operation at the commander's request.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cancelSeaOperation</c>.</para>
    /// <para>When to use: When a reply cancels an operation.</para>
    /// <para>Expected outcome: A step that ends a mustering or assaulting operation, turns a transit back, and leaves a return alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static OperationStep Cancel(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(facts);
        switch (operation.Phase)
        {
            case OperationPhase.Muster:
                ImmutableArray<UnitId> ids = [.. operation.Units, .. operation.Carriers];
                return OperationStepHelpers.Ended(OperationOutcome.Abandoned, "cancel-muster", OperationStepHelpers.CancelAll(ids), ids);
            case OperationPhase.Transit:
                return TurnBack(operation, facts);
            case OperationPhase.Assault:
                return OperationStepHelpers.Ended(OperationOutcome.Abandoned, "cancel-assault", [], []);
            default:
                return OperationStepHelpers.Running(operation, [], [], "already returning");
        }
    }

    /// <summary>Turns a sea operation back toward a port.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>turnSeaOperationBack</c>: the ships sail for the nearest port and the troops ashore hold where they are.</para>
    /// <para>When to use: When a transit is cancelled, times out or stalls.</para>
    /// <para>Expected outcome: A running step in the return phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static OperationStep TurnBack(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(facts);
        ImmutableArray<UnitId> ships = [.. operation.Carriers.Where(facts.UnitHex.ContainsKey)];
        HexCell fromHex = ships.IsEmpty ? operation.Muster : facts.UnitHex.GetValueOrDefault(ships[0], operation.Muster);
        HexCell port = ships.IsEmpty ? operation.Muster : facts.ChooseReturnPort(fromHex) ?? operation.Muster;
        UnitId[] present = [.. operation.Units.Where(facts.UnitHex.ContainsKey)];
        ImmutableArray<UnitId> carried = [.. present.Where(unit => IsCarried(unit, facts, ships))];
        UnitId[] ashore = [.. present.Where(unit => !IsCarried(unit, facts, ships))];
        List<OperationAction> actions =
        [
            .. ships.Select(ship => OperationAction.March(ship, port)),
            .. ashore.Select(unit => OperationAction.Defend(unit, facts.UnitHex[unit])),
        ];
        Operation next = OperationStepHelpers.Continue(operation, carried, ships, OperationPhase.Return, facts.TurnNumber, operation.Landing, port);
        return OperationStepHelpers.Running(next, actions, [], "transit-return");
    }

    private static bool IsCarried(UnitId unit, OperationFacts facts, ImmutableArray<UnitId> carriers) =>
        facts.CarrierByCargo.TryGetValue(unit, out UnitId carrier) && carriers.Contains(carrier);

    private static List<Allowed> OrdersAssigned(Operation operation, bool ship, bool carried)
    {
        if (operation.Phase == OperationPhase.Muster)
        {
            return [new(StandingOrderType.March, operation.Muster), new(StandingOrderType.Defend, operation.Muster)];
        }

        if (operation.Phase == OperationPhase.Transit && ship && operation.Landing is { } landing)
        {
            return [new(StandingOrderType.March, landing)];
        }

        if ((operation.Phase == OperationPhase.Transit && !ship && !carried) || (operation.Phase == OperationPhase.Assault && !ship))
        {
            return [new(StandingOrderType.March, operation.Objective), new(StandingOrderType.Defend, operation.Objective)];
        }

        return operation.Phase == OperationPhase.Return && ship ? [new(StandingOrderType.March, operation.Muster)] : [];
    }

    private static bool HasForeignOrder(UnitId unit, Operation operation, OperationFacts facts, bool ship, bool carried) =>
        facts.StoredOrders.TryGetValue(unit, out StoredOrderFact? order) && !OrdersAssigned(operation, ship, carried).Any(allowed => allowed.Type == order.Type && allowed.Hex == order.Hex);

    private static Remaining RemainingForce(Operation operation, OperationFacts facts, bool honorLaunchTick)
    {
        UnitId[] presentUnits = [.. operation.Units.Where(facts.UnitHex.ContainsKey)];
        ImmutableArray<UnitId> presentShips = [.. operation.Carriers.Where(facts.UnitHex.ContainsKey)];
        HashSet<UnitId> released = [];
        bool claimedThisTurn = honorLaunchTick && operation.LaunchedTurn == facts.TurnNumber;
        if (!claimedThisTurn)
        {
            foreach (UnitId unit in presentUnits.Where(unit => HasForeignOrder(unit, operation, facts, false, IsCarried(unit, facts, presentShips))))
            {
                released.Add(unit);
            }

            foreach (UnitId ship in presentShips.Where(ship => HasForeignOrder(ship, operation, facts, true, false)))
            {
                released.Add(ship);
            }
        }

        foreach (UnitId ship in presentShips.Where(released.Contains))
        {
            foreach (UnitId unit in presentUnits.Where(unit => facts.CarrierByCargo.TryGetValue(unit, out UnitId carrier) && carrier == ship))
            {
                released.Add(unit);
            }
        }

        return new Remaining(
            [.. presentUnits.Where(unit => !released.Contains(unit))],
            [.. presentShips.Where(ship => !released.Contains(ship))],
            [.. presentUnits.Where(released.Contains), .. presentShips.Where(released.Contains)]);
    }

    private static bool IsLandedWave(UnitId unit, Operation operation, OperationFacts facts)
    {
        bool orderedOntoObjective = facts.StoredOrders.TryGetValue(unit, out StoredOrderFact? order)
            && order.Type is StandingOrderType.March or StandingOrderType.Defend && order.Hex == operation.Objective;
        HexCell? hex = facts.UnitHex.TryGetValue(unit, out HexCell found) ? found : null;
        return orderedOntoObjective || (hex is not null && (hex == operation.Landing || hex == operation.Objective));
    }

    private static ImmutableArray<UnitId> DropUncarried(Operation operation, OperationFacts facts, Remaining force)
    {
        if (operation.Phase is not (OperationPhase.Transit or OperationPhase.Return))
        {
            return force.Units;
        }

        return [.. force.Units.Where(unit => IsCarried(unit, facts, force.Carriers) || (operation.Phase != OperationPhase.Return && IsLandedWave(unit, operation, facts)))];
    }

    private static OperationOutcome DepartureOutcome(Operation operation, ImmutableArray<UnitId> released, OperationFacts facts) =>
        operation.Units.Concat(operation.Carriers).Where(id => !released.Contains(id)).Any(id => !facts.UnitHex.ContainsKey(id)) ? OperationOutcome.Lost : OperationOutcome.Abandoned;

    private static (List<OperationAction> Actions, ImmutableArray<UnitId> Carriers) UnloadAtLanding(
        Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers)
    {
        List<OperationAction> actions = [];
        HashSet<UnitId> departed = [];
        if (operation.Landing is { } landing)
        {
            foreach (UnitId ship in carriers.Where(ship => facts.UnitHex.TryGetValue(ship, out HexCell hex) && hex == landing))
            {
                UnitId[] cargo = [.. units.Where(unit => facts.CarrierByCargo.TryGetValue(unit, out UnitId carrier) && carrier == ship)];
                actions.AddRange(cargo.Select(OperationAction.Unload));
                actions.AddRange(cargo.Select(unit => landing == operation.Objective ? OperationAction.Defend(unit, operation.Objective) : OperationAction.March(unit, operation.Objective)));
                actions.Add(OperationAction.Defend(ship, landing));
                departed.Add(ship);
            }
        }

        ImmutableArray<UnitId> stillSailing = [.. carriers.Where(ship => !departed.Contains(ship))];
        if (operation.Landing is { } target)
        {
            actions.AddRange(stillSailing.Where(ship => !facts.StoredOrders.ContainsKey(ship)).Select(ship => OperationAction.March(ship, target)));
        }

        return (actions, stillSailing);
    }

    private static OperationStep AdvanceTransit(Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers, ImmutableArray<UnitId> released)
    {
        if (carriers.IsEmpty && units.IsEmpty)
        {
            OperationOutcome outcome = DepartureOutcome(operation, released, facts);
            return OperationStepHelpers.Ended(outcome, outcome == OperationOutcome.Abandoned ? "transit-abandoned" : "transit-lost", [], released);
        }

        if (units.IsEmpty)
        {
            return OperationStepHelpers.Ended(DepartureOutcome(operation, released, facts), "transit-empty", OperationStepHelpers.CancelAll(carriers), released);
        }

        if (carriers.IsEmpty)
        {
            return OperationStepHelpers.Running(OperationStepHelpers.Continue(operation, units, [], OperationPhase.Assault, facts.TurnNumber), [], released, "transit-assault");
        }

        bool objectiveGone = !facts.ObjectiveIsEnemyCity && !facts.ObjectiveIsOwn;
        if (objectiveGone || OperationStepHelpers.Elapsed(operation, facts) >= OperationRules.TransitTimeoutTurns)
        {
            OperationStep turned = TurnBack(OperationStepHelpers.Continue(operation, units, carriers, operation.Phase, operation.PhaseTurn), facts);
            return turned with { ReleasedIds = released };
        }

        (List<OperationAction> actions, ImmutableArray<UnitId> sailing) = UnloadAtLanding(operation, facts, units, carriers);
        if (sailing.IsEmpty)
        {
            return OperationStepHelpers.Running(OperationStepHelpers.Continue(operation, units, [], OperationPhase.Assault, facts.TurnNumber), actions, released, "transit-assault");
        }

        bool landedThisTick = sailing.Length < carriers.Length;
        (SailWatch Watch, bool Stalled)? sail = landedThisTick ? null : SeaOperationStall.Watch(operation, facts, sailing);
        if (sail is { Stalled: true })
        {
            return StalledTransit(operation, facts, units, sailing, released);
        }

        Operation next = OperationStepHelpers.Continue(operation, units, sailing, OperationPhase.Transit, operation.PhaseTurn, sailWatch: sail?.Watch, watchGiven: true);
        return OperationStepHelpers.Running(next, actions, released, "transit-sail");
    }

    private static OperationStep StalledTransit(Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers, ImmutableArray<UnitId> released)
    {
        HexCell fromHex = carriers.IsEmpty ? operation.Muster : facts.UnitHex.GetValueOrDefault(carriers[0], operation.Muster);
        if (!operation.LandingRepicked && operation.Landing is { } current && facts.ChooseLanding(fromHex, current) is { } landing)
        {
            Operation next = OperationStepHelpers.Continue(
                operation, units, carriers, OperationPhase.Transit, operation.PhaseTurn, landing, sailWatch: null, watchGiven: true, repicked: true);
            return OperationStepHelpers.Running(next, carriers.Select(ship => OperationAction.March(ship, landing)), released, "transit-relanding");
        }

        OperationStep turned = TurnBack(OperationStepHelpers.Continue(operation, units, carriers, operation.Phase, operation.PhaseTurn), facts);
        return turned with { ReleasedIds = released, Reason = "transit-stalled" };
    }

    private static OperationStep AdvanceAssault(Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers, ImmutableArray<UnitId> released)
    {
        if (units.IsEmpty)
        {
            return OperationStepHelpers.Ended(OperationOutcome.Lost, "assault-lost", [], released);
        }

        if (facts.ObjectiveIsOwn)
        {
            IEnumerable<OperationAction> holding = units
                .Where(unit => facts.UnitHex.TryGetValue(unit, out HexCell hex) && hex == operation.Objective)
                .Select(unit => OperationAction.Defend(unit, operation.Objective));
            return OperationStepHelpers.Ended(OperationOutcome.Completed, "assault-completed", holding, released);
        }

        if (OperationStepHelpers.Elapsed(operation, facts) >= OperationRules.AssaultTimeoutTurns)
        {
            return OperationStepHelpers.Ended(OperationOutcome.Abandoned, "assault-timeout", [], released);
        }

        IEnumerable<OperationAction> marches = units.Where(unit => !facts.StoredOrders.ContainsKey(unit)).Select(unit => OperationAction.March(unit, operation.Objective));
        return OperationStepHelpers.Running(
            OperationStepHelpers.Continue(operation, units, carriers, OperationPhase.Assault, operation.PhaseTurn), marches, released, "assault-march");
    }
}
