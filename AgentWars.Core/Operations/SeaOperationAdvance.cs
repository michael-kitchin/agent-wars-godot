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
    /// <summary>The part of an operation that is still under its command.</summary>
    /// <remarks>
    /// <para>Purpose: Splits the present troops and ships into those that stay and those that got another order and left the operation.</para>
    /// <para>When to use: Made by <see cref="RemainingForce"/> and read by <see cref="Advance"/> for each step.</para>
    /// <para>Expected outcome: An immutable value. A released ship takes the troops aboard it along.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Units">The troops that stay in the operation.</param>
    /// <param name="Carriers">The ships that stay in the operation.</param>
    /// <param name="Released">The troops and ships that were given another order.</param>
    private sealed record Remaining(ImmutableArray<UnitId> Units, ImmutableArray<UnitId> Carriers, ImmutableArray<UnitId> Released);

    /// <summary>A standing order that the operation itself may give a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Names one order type and hex, so a stored order can be checked against the orders the operation hands out.</para>
    /// <para>When to use: Made by <see cref="OrdersAssigned"/> and compared by <see cref="HasForeignOrder"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Type">The order type.</param>
    /// <param name="Hex">The hex the order points at.</param>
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

    /// <summary>Tells whether a unit sits in one of the given ships.</summary>
    /// <remarks>
    /// <para>Purpose: Separates troops at sea from troops that already landed.</para>
    /// <para>When to use: By the turn back, the force count and the drop of troops that are not carried.</para>
    /// <para>Expected outcome: True when the unit's carrier in the facts is one of the ships.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="facts">The facts of the step, which map cargo to carrier.</param>
    /// <param name="carriers">The ships to look for.</param>
    private static bool IsCarried(UnitId unit, OperationFacts facts, ImmutableArray<UnitId> carriers) =>
        facts.CarrierByCargo.TryGetValue(unit, out UnitId carrier) && carriers.Contains(carrier);

    /// <summary>Lists the standing orders that the operation itself gives in its current phase.</summary>
    /// <remarks>
    /// <para>Purpose: Defines which stored orders belong to the operation, so any other order shows that the commander took the unit for something else.</para>
    /// <para>When to use: By <see cref="HasForeignOrder"/>.</para>
    /// <para>Expected outcome: Muster: march or defend on the muster hex. Transit ships: march to the landing. Troops ashore in transit or assault: march or defend on the objective. Returning ships: march to the muster hex. Otherwise none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="ship">Whether the unit is a ship.</param>
    /// <param name="carried">Whether the unit sits in a ship.</param>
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

    /// <summary>Tells whether a unit holds an order that the operation did not give.</summary>
    /// <remarks>
    /// <para>Purpose: Finds units that a commander has taken for other work, which must leave the operation.</para>
    /// <para>When to use: By <see cref="RemainingForce"/> for each present troop and ship.</para>
    /// <para>Expected outcome: True when the unit has a stored order that matches none of the orders of <see cref="OrdersAssigned"/>. A unit with no order is not foreign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step, which hold the stored orders.</param>
    /// <param name="ship">Whether the unit is a ship.</param>
    /// <param name="carried">Whether the unit sits in a ship.</param>
    private static bool HasForeignOrder(UnitId unit, Operation operation, OperationFacts facts, bool ship, bool carried) =>
        facts.StoredOrders.TryGetValue(unit, out StoredOrderFact? order) && !OrdersAssigned(operation, ship, carried).Any(allowed => allowed.Type == order.Type && allowed.Hex == order.Hex);

    /// <summary>Works out which troops and ships stay in the operation.</summary>
    /// <remarks>
    /// <para>Purpose: Drops units that left the map, releases units with a foreign order, and releases the troops aboard a released ship. A force launched this turn keeps its launch tick and is not checked.</para>
    /// <para>When to use: At the start of each step, and by <see cref="ReleasedIds"/> without the launch tick.</para>
    /// <para>Expected outcome: The remaining troops, the remaining ships and the released ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="honorLaunchTick">Whether a force launched this turn is spared the foreign order check.</param>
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

    /// <summary>Tells whether a troop unit already landed for the assault.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps troops that went ashore in the operation although no ship carries them.</para>
    /// <para>When to use: By <see cref="DropUncarried"/> in the transit phase.</para>
    /// <para>Expected outcome: True when the unit is ordered to march or defend on the objective, or stands on the landing or objective hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The troop unit.</param>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    private static bool IsLandedWave(UnitId unit, Operation operation, OperationFacts facts)
    {
        bool orderedOntoObjective = facts.StoredOrders.TryGetValue(unit, out StoredOrderFact? order)
            && order.Type is StandingOrderType.March or StandingOrderType.Defend && order.Hex == operation.Objective;
        HexCell? hex = facts.UnitHex.TryGetValue(unit, out HexCell found) ? found : null;
        return orderedOntoObjective || (hex is not null && (hex == operation.Landing || hex == operation.Objective));
    }

    /// <summary>Drops troops that no longer belong to a transit or return.</summary>
    /// <remarks>
    /// <para>Purpose: In transit and return only troops aboard a remaining ship count, and in transit also the landed wave. Other troops are left behind.</para>
    /// <para>When to use: At the start of each step, after <see cref="RemainingForce"/>.</para>
    /// <para>Expected outcome: The remaining troops unchanged in the other phases, otherwise the carried troops and, outside the return, the landed wave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="force">The remaining force.</param>
    private static ImmutableArray<UnitId> DropUncarried(Operation operation, OperationFacts facts, Remaining force)
    {
        if (operation.Phase is not (OperationPhase.Transit or OperationPhase.Return))
        {
            return force.Units;
        }

        return [.. force.Units.Where(unit => IsCarried(unit, facts, force.Carriers) || (operation.Phase != OperationPhase.Return && IsLandedWave(unit, operation, facts)))];
    }

    /// <summary>Decides whether an operation with nothing left was lost or abandoned.</summary>
    /// <remarks>
    /// <para>Purpose: Units that are missing from the map without having been released were destroyed, which is a loss. Otherwise the commander took them away.</para>
    /// <para>When to use: When a transit has no troops or no ships left.</para>
    /// <para>Expected outcome: Lost when an unreleased troop or ship is gone from the map, otherwise abandoned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="released">The units that were given another order.</param>
    /// <param name="facts">The facts of the step.</param>
    private static OperationOutcome DepartureOutcome(Operation operation, ImmutableArray<UnitId> released, OperationFacts facts) =>
        operation.Units.Concat(operation.Carriers).Where(id => !released.Contains(id)).Any(id => !facts.UnitHex.ContainsKey(id)) ? OperationOutcome.Lost : OperationOutcome.Abandoned;

    /// <summary>Unloads the ships that reached the landing hex.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the troops of each arrived ship ashore with a march to the objective, or a defend when the landing is the objective, and tells the ship to stay. Ships still at sea without an order are sent to the landing.</para>
    /// <para>When to use: Each step of the transit phase.</para>
    /// <para>Expected outcome: The actions and the ships that are still sailing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="units">The troops that remain.</param>
    /// <param name="carriers">The ships that remain.</param>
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

    /// <summary>Steps the transit phase.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the operation when nothing is left, moves to the assault when the troops are ashore or the last ship unloaded, turns back when the objective is gone or the transit times out, and otherwise keeps the ships sailing while watching for a stall.</para>
    /// <para>When to use: By <see cref="Advance"/> while the operation is in the transit phase.</para>
    /// <para>Expected outcome: An ended step, a step in the assault phase, a turn back, a landing change after a stall, or a running step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="units">The troops that remain.</param>
    /// <param name="carriers">The ships that remain.</param>
    /// <param name="released">The units that left the operation.</param>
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

    /// <summary>Handles a transit whose ships stopped making progress.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a stalled sailing one new landing hex, and turns the operation back when that was already used or no other landing exists.</para>
    /// <para>When to use: By <see cref="AdvanceTransit"/> when the stall watch reports a stall.</para>
    /// <para>Expected outcome: A running step toward the new landing, or a turn back with the reason set to a stalled transit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="units">The troops that remain.</param>
    /// <param name="carriers">The ships that are still sailing.</param>
    /// <param name="released">The units that left the operation.</param>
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

    /// <summary>Steps the assault phase.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the operation as lost when no troops remain, as completed when the objective is held, and as abandoned on a timeout. Otherwise it sends troops that have no order toward the objective.</para>
    /// <para>When to use: By <see cref="Advance"/> while the operation is in the assault phase.</para>
    /// <para>Expected outcome: An ended step, or a running step with the march actions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="units">The troops that remain.</param>
    /// <param name="carriers">The ships that remain.</param>
    /// <param name="released">The units that left the operation.</param>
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
