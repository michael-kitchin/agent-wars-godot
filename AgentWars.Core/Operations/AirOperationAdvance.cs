using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Steps an air drop through its phases.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>airOperationAdvance.ts</c>: the infantry gathers on the airfield, boards the aircraft, the aircraft flies the drop, and the infantry assaults the city. The aircraft holds fire while the drop is prepared.</para>
/// <para>When to use: By <see cref="OperationAdvance"/>.</para>
/// <para>Expected outcome: Static rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AirOperationAdvance
{
    private sealed record Phase(Operation Operation, OperationFacts Facts, UnitId Carrier, HexCell CarrierHex, ImmutableArray<UnitId> Live, int Elapsed);

    /// <summary>Advances an air operation by one step.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>advanceAirOperation</c>.</para>
    /// <para>When to use: Once for each stored air operation, each turn.</para>
    /// <para>Expected outcome: The step. An operation whose aircraft is gone ends as lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static OperationStep Advance(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(facts);
        GameLog.Debug("Advancing air operation {0} in {1}", operation.Id, operation.Phase);
        ImmutableArray<UnitId> live = LiveInfantry(operation, facts);
        if (operation.Carriers.IsDefaultOrEmpty || !facts.UnitHex.TryGetValue(operation.Carriers[0], out HexCell carrierHex))
        {
            IEnumerable<OperationAction> cancels = operation.Phase == OperationPhase.Muster ? live.Select(OperationAction.Cancel) : [];
            return End(OperationOutcome.Lost, "carrier-missing", cancels, [], null, facts);
        }

        Phase input = new(operation, facts, operation.Carriers[0], carrierHex, live, facts.TurnNumber - operation.PhaseTurn);
        return operation.Phase switch
        {
            OperationPhase.Muster => Muster(input),
            OperationPhase.Transit => Transit(input),
            OperationPhase.Assault => Assault(input),
            _ => OperationStepHelpers.Running(operation, [], [], "already-returning"),
        };
    }

    /// <summary>Cancels an air operation at the commander's request.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cancelAirOperation</c>.</para>
    /// <para>When to use: When a reply cancels an operation.</para>
    /// <para>Expected outcome: A step that ends the operation and takes the infantry off or lets it go, and leaves a return alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static OperationStep Cancel(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(facts);
        UnitId? carrier = operation.Carriers.IsDefaultOrEmpty ? null : operation.Carriers[0];
        ImmutableArray<UnitId> live = LiveInfantry(operation, facts);
        if (operation.Phase == OperationPhase.Return)
        {
            return OperationStepHelpers.Running(operation, [], [], "already-returning");
        }

        if (carrier is not { } id || !facts.UnitHex.ContainsKey(id))
        {
            IEnumerable<OperationAction> cancels = operation.Phase == OperationPhase.Muster ? live.Select(OperationAction.Cancel) : [];
            return End(OperationOutcome.Lost, "carrier-missing", cancels, [], null, facts);
        }

        bool assault = operation.Phase == OperationPhase.Assault;
        return End(OperationOutcome.Abandoned, assault ? "cancel-assault" : "cancel", assault ? [] : live.SelectMany(unit => Detach(facts, unit, carrier)), [], carrier, facts);
    }

    private static OperationStep End(OperationOutcome outcome, string reason, IEnumerable<OperationAction> actions, IEnumerable<UnitId> released, UnitId? carrier, OperationFacts facts)
    {
        List<OperationAction> all = [.. actions];
        if (carrier is { } id && facts.UnitHex.TryGetValue(id, out HexCell hex))
        {
            all.Add(OperationAction.Defend(id, hex));
        }

        return OperationStepHelpers.Ended(outcome, reason, all, released);
    }

    private static OperationStep Keep(Operation operation, OperationFacts facts, IEnumerable<OperationAction> actions, string reason, IEnumerable<UnitId> released, OperationPhase? phase = null, ImmutableArray<UnitId>? units = null)
    {
        OperationPhase target = phase ?? operation.Phase;
        ImmutableArray<UnitId> kept = units ?? operation.Units;
        Operation next = target == operation.Phase && kept.SequenceEqual(operation.Units)
            ? operation
            : operation with { Units = kept, Phase = target, PhaseTurn = target == operation.Phase ? operation.PhaseTurn : facts.TurnNumber };
        return OperationStepHelpers.Running(next, actions, released, reason);
    }

    private static IEnumerable<OperationAction> HoldUnless(OperationFacts facts, UnitId carrier) =>
        facts.StoredOrders.TryGetValue(carrier, out StoredOrderFact? order) && order.Type == StandingOrderType.HoldFire ? [] : [OperationAction.HoldFire(carrier)];

    private static bool Aboard(OperationFacts facts, UnitId infantry, UnitId carrier) =>
        facts.CarrierByCargo.TryGetValue(infantry, out UnitId held) && held == carrier;

    private static List<OperationAction> Detach(OperationFacts facts, UnitId infantry, UnitId? carrier)
    {
        if (!facts.UnitHex.ContainsKey(infantry))
        {
            return [];
        }

        if (carrier is { } id && Aboard(facts, infantry, id))
        {
            List<OperationAction> actions = [OperationAction.Unload(infantry)];
            if (facts.UnitHex.TryGetValue(id, out HexCell hex))
            {
                actions.Add(OperationAction.Defend(infantry, hex));
            }

            return actions;
        }

        return [OperationAction.Cancel(infantry)];
    }

    private static ImmutableArray<UnitId> LiveInfantry(Operation operation, OperationFacts facts) => [.. operation.Units.Where(facts.UnitHex.ContainsKey)];

    private static OperationStep Muster(Phase input)
    {
        (Operation operation, OperationFacts facts, UnitId carrier, HexCell carrierHex, ImmutableArray<UnitId> live, int elapsed) = (input.Operation, input.Facts, input.Carrier, input.CarrierHex, input.Live, input.Elapsed);
        if (live.IsEmpty)
        {
            return End(OperationOutcome.Abandoned, "infantry-missing", [], [], carrier, facts);
        }

        if (carrierHex != operation.Muster)
        {
            return End(OperationOutcome.Abandoned, "carrier-left", live.SelectMany(unit => Detach(facts, unit, carrier)), [], carrier, facts);
        }

        bool launchTick = operation.LaunchedTurn == facts.TurnNumber;
        bool GivenOwnOrder(UnitId unit)
        {
            if (launchTick || !facts.StoredOrders.TryGetValue(unit, out StoredOrderFact? stored))
            {
                return false;
            }

            bool onMuster = stored.Type is StandingOrderType.March or StandingOrderType.Defend && stored.Hex == operation.Muster;
            return !onMuster;
        }

        ImmutableArray<UnitId> released = [.. live.Where(GivenOwnOrder)];
        ImmutableArray<UnitId> kept = [.. live.Where(unit => !GivenOwnOrder(unit))];
        if (kept.IsEmpty)
        {
            return End(OperationOutcome.Abandoned, "infantry-order", [], released, carrier, facts);
        }

        if (elapsed >= OperationRules.MusterTimeoutTurns)
        {
            return End(OperationOutcome.Abandoned, "muster-timeout", kept.SelectMany(unit => Detach(facts, unit, carrier)), released, carrier, facts);
        }

        if (kept.All(unit => facts.UnitHex.TryGetValue(unit, out HexCell hex) && hex == operation.Muster))
        {
            IEnumerable<OperationAction> loading = [.. HoldUnless(facts, carrier), .. kept.SelectMany(unit => new[] { OperationAction.Cancel(unit), OperationAction.Embark(unit, carrier) })];
            return Keep(operation, facts, loading, "loaded", released, OperationPhase.Transit, kept);
        }

        IEnumerable<OperationAction> marches = kept
            .Where(unit => !(facts.UnitHex.TryGetValue(unit, out HexCell hex) && hex == operation.Muster))
            .Where(unit => !(facts.StoredOrders.TryGetValue(unit, out StoredOrderFact? stored) && stored.Type == StandingOrderType.March && stored.Hex == operation.Muster))
            .Select(unit => OperationAction.March(unit, operation.Muster));
        return Keep(operation, facts, [.. HoldUnless(facts, carrier), .. marches], "mustering", released, null, kept);
    }

    private static OperationStep Transit(Phase input)
    {
        (Operation operation, OperationFacts facts, UnitId carrier, HexCell carrierHex, ImmutableArray<UnitId> live, int elapsed) = (input.Operation, input.Facts, input.Carrier, input.CarrierHex, input.Live, input.Elapsed);
        if (live.IsEmpty)
        {
            return End(OperationOutcome.Lost, "infantry-missing", [], [], carrier, facts);
        }

        ImmutableArray<UnitId> onBoard = [.. live.Where(unit => Aboard(facts, unit, carrier))];
        ImmutableArray<UnitId> ashore = [.. live.Where(unit => !Aboard(facts, unit, carrier))];
        OperationAction[] defendWhereTheyStand = [.. ashore.Where(facts.UnitHex.ContainsKey).Select(unit => OperationAction.Defend(unit, facts.UnitHex[unit]))];
        if (onBoard.IsEmpty)
        {
            ImmutableArray<UnitId> onObjective = [.. ashore.Where(unit => facts.UnitHex.TryGetValue(unit, out HexCell hex) && hex == operation.Objective)];
            if (!onObjective.IsEmpty && facts.ObjectiveIsOwn)
            {
                return End(OperationOutcome.Completed, "objective-held", [], [], carrier, facts);
            }

            return !onObjective.IsEmpty
                ? Keep(operation, facts, defendWhereTheyStand, "assault", [], OperationPhase.Assault, onObjective)
                : End(OperationOutcome.Abandoned, "landed-elsewhere", defendWhereTheyStand, [], carrier, facts);
        }

        bool dropIllegal = (!facts.ObjectiveIsEnemyCity && !facts.ObjectiveIsOwn) || facts.ObjectiveHasEnemyUnit || elapsed >= OperationRules.AirTransitTimeoutTurns;
        if (dropIllegal)
        {
            IEnumerable<OperationAction> unloading = [.. defendWhereTheyStand, .. onBoard.SelectMany(unit => new[] { OperationAction.Unload(unit), OperationAction.Defend(unit, carrierHex) })];
            return End(OperationOutcome.Abandoned, "transit-unload", unloading, [], carrier, facts);
        }

        return Keep(operation, facts, defendWhereTheyStand, "in-transit", [], null, onBoard);
    }

    private static OperationStep Assault(Phase input)
    {
        if (input.Live.IsEmpty)
        {
            return End(OperationOutcome.Lost, "infantry-missing", [], [], input.Carrier, input.Facts);
        }

        if (input.Facts.ObjectiveIsOwn)
        {
            return End(OperationOutcome.Completed, "objective-held", [], [], input.Carrier, input.Facts);
        }

        return input.Elapsed >= OperationRules.AssaultTimeoutTurns
            ? End(OperationOutcome.Abandoned, "assault-timeout", [], [], input.Carrier, input.Facts)
            : Keep(input.Operation, input.Facts, [], "holding", [], null, input.Live);
    }
}
