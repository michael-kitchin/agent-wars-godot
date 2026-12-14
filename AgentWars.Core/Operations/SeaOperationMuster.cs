using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Steps a sea operation through its muster phase.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seaOperationMuster.ts</c>: the troops and ships gather on the muster hex, and when they are ready the troops board and the ships sail for the landing hex.</para>
/// <para>When to use: By <see cref="SeaOperationAdvance"/>.</para>
/// <para>Expected outcome: Static rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeaOperationMuster
{
    /// <summary>Advances a sea operation that is mustering.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>advanceSeaMuster</c>. An operation without troops or without ships ends, a timeout without enough force abandons it, and a ready force loads. Otherwise the force goes on gathering.</para>
    /// <para>When to use: Once for each step of the muster phase.</para>
    /// <para>Expected outcome: The step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="units">The troops that remain.</param>
    /// <param name="carriers">The ships that remain.</param>
    /// <param name="released">The units that left the operation.</param>
    public static OperationStep Advance(Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers, ImmutableArray<UnitId> released)
    {
        GameLog.Trace("Mustering {0}", operation.Id);
        UnitId[] remaining = [.. units, .. carriers];
        if (units.IsEmpty || carriers.IsEmpty)
        {
            return OperationStepHelpers.Ended(EmptyOutcome(operation, facts, units, carriers, released), "muster-empty", OperationStepHelpers.CancelAll(remaining), released);
        }

        UnitId[] present = [.. units.Where(unit => facts.UnitHex.GetValueOrDefault(unit) == operation.Muster && facts.UnitHex.ContainsKey(unit))];
        UnitId[] shipsPresent = [.. carriers.Where(ship => facts.UnitHex.TryGetValue(ship, out HexCell hex) && hex == operation.Muster)];
        bool timedOut = OperationStepHelpers.Elapsed(operation, facts) >= OperationRules.MusterTimeoutTurns;
        bool ready = SeaMusterRules.Ready(
            [.. present.Select(unit => unit.Type)], units.Length, shipsPresent.Length, carriers.Length, timedOut,
            operation.MinGroundUnits ?? OperationRules.MinGroundUnits, operation.PurposeOrRaid == OperationPurpose.Campaign);
        if (timedOut && !ready)
        {
            return OperationStepHelpers.Ended(OperationOutcome.Abandoned, "muster-timeout", OperationStepHelpers.CancelAll(remaining), released);
        }

        if (ready)
        {
            if (facts.ChooseLanding(operation.Muster, null) is not { } landing)
            {
                return OperationStepHelpers.Ended(OperationOutcome.Abandoned, "muster-no-landing", OperationStepHelpers.CancelAll(remaining), released);
            }

            OperationStep loaded = LoadAndSail(operation, facts, units, carriers, present, shipsPresent, landing);
            return loaded with { ReleasedIds = released };
        }

        List<OperationAction> actions = [.. remaining.Select(unit => GatherAction(unit, operation.Muster, facts)).OfType<OperationAction>()];
        return OperationStepHelpers.Running(
            OperationStepHelpers.Continue(operation, units, carriers, OperationPhase.Muster, operation.PhaseTurn), actions, released, "muster-gather");
    }

    private static OperationOutcome EmptyOutcome(Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers, ImmutableArray<UnitId> released)
    {
        bool LostFrom(IEnumerable<UnitId> ids) => ids.Any(id => !released.Contains(id) && !facts.UnitHex.ContainsKey(id));
        bool groundLost = units.IsEmpty && LostFrom(operation.Units);
        bool shipsLost = carriers.IsEmpty && LostFrom(operation.Carriers);
        return groundLost || shipsLost ? OperationOutcome.Lost : OperationOutcome.Abandoned;
    }

    private static OperationAction? GatherAction(UnitId unit, HexCell muster, OperationFacts facts)
    {
        StoredOrderFact? order = facts.StoredOrders.GetValueOrDefault(unit);
        if (facts.UnitHex.TryGetValue(unit, out HexCell hex) && hex == muster)
        {
            return order is { Type: Orders.StandingOrderType.Defend } && order.Hex == muster ? null : OperationAction.Defend(unit, muster);
        }

        return order is { Type: Orders.StandingOrderType.March } && order.Hex == muster ? null : OperationAction.March(unit, muster);
    }

    private static OperationStep LoadAndSail(
        Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers, UnitId[] present, UnitId[] shipsPresent, HexCell landing)
    {
        List<UnitId> waiting = [.. present];
        HashSet<UnitId> embarked = [];
        HashSet<UnitId> loadedShips = [];
        List<OperationAction> actions = [];
        foreach (UnitId ship in shipsPresent.OrderBy(unit => unit.ToString(), StringComparer.Ordinal))
        {
            if (waiting.Count == 0)
            {
                break;
            }

            ImmutableArray<UnitId> chosen = LiftRules.FillShip(waiting);
            if (chosen.IsEmpty)
            {
                break;
            }

            foreach (UnitId unit in chosen)
            {
                actions.Add(OperationAction.Cancel(unit));
                actions.Add(OperationAction.Embark(unit, ship));
                embarked.Add(unit);
            }

            loadedShips.Add(ship);
            waiting.RemoveAll(chosen.Contains);
        }

        actions.AddRange(loadedShips.OrderBy(unit => unit.ToString(), StringComparer.Ordinal).Select(ship => OperationAction.March(ship, landing)));
        actions.AddRange(carriers.Where(ship => !loadedShips.Contains(ship)).Select(OperationAction.Cancel));
        actions.AddRange(units.Where(unit => !embarked.Contains(unit)).Select(OperationAction.Cancel));
        Operation next = OperationStepHelpers.Continue(
            operation, [.. units.Where(embarked.Contains)], [.. carriers.Where(loadedShips.Contains)], OperationPhase.Transit, facts.TurnNumber, landing);
        return OperationStepHelpers.Running(next, actions, [], "muster-loaded");
    }
}
