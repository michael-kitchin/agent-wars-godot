using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Steps a sea operation through its return phase.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seaOperationReturn.ts</c>: the ships sail back to the muster port and unload there, or unload where they are when they have stalled.</para>
/// <para>When to use: By <see cref="SeaOperationAdvance"/>.</para>
/// <para>Expected outcome: Static rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeaOperationReturn
{
    /// <summary>Advances a sea operation that is returning.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>advanceReturn</c>.</para>
    /// <para>When to use: Once for each step of the return phase.</para>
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
        GameLog.Trace("Returning {0}", operation.Id);
        if (carriers.IsEmpty)
        {
            return OperationStepHelpers.Ended(OperationOutcome.Lost, "return-lost", [], released);
        }

        (List<OperationAction> actions, ImmutableArray<UnitId> keptUnits, ImmutableArray<UnitId> sailing) = UnloadAtHome(operation, facts, units, carriers);
        if (sailing.IsEmpty)
        {
            return OperationStepHelpers.Ended(OperationOutcome.Abandoned, "return-home", actions, released);
        }

        bool arrivedThisTick = sailing.Length < carriers.Length;
        (SailWatch Watch, bool Stalled)? sail = arrivedThisTick ? null : SeaOperationStall.Watch(operation, facts, sailing);
        if (sail is { Stalled: true })
        {
            return OperationStepHelpers.Ended(OperationOutcome.Abandoned, "return-stalled", StuckReturnActions(facts, keptUnits, sailing), released);
        }

        Operation next = OperationStepHelpers.Continue(operation, keptUnits, sailing, OperationPhase.Return, operation.PhaseTurn, sailWatch: sail?.Watch, watchGiven: true);
        return OperationStepHelpers.Running(next, actions, released, "return-sail");
    }

    /// <summary>Unloads the ships that are back at the muster hex.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the cargo of each arrived ship ashore to defend the muster hex, tells the ship to stay, and sends ships still at sea and without an order to the muster hex.</para>
    /// <para>When to use: Each step of the return phase.</para>
    /// <para>Expected outcome: The actions, the troops that were not unloaded and the ships still sailing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="units">The troops that remain.</param>
    /// <param name="carriers">The ships that remain.</param>
    private static (List<OperationAction> Actions, ImmutableArray<UnitId> Units, ImmutableArray<UnitId> Carriers) UnloadAtHome(
        Operation operation, OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers)
    {
        List<OperationAction> actions = [];
        HashSet<UnitId> departed = [];
        HashSet<UnitId> dropped = [];
        foreach (UnitId ship in carriers)
        {
            if (!facts.UnitHex.TryGetValue(ship, out HexCell hex) || hex != operation.Muster)
            {
                continue;
            }

            foreach (UnitId unit in units.Where(unit => facts.CarrierByCargo.GetValueOrDefault(unit) == ship && facts.CarrierByCargo.ContainsKey(unit)))
            {
                actions.Add(OperationAction.Unload(unit));
                actions.Add(OperationAction.Defend(unit, operation.Muster));
                dropped.Add(unit);
            }

            actions.Add(OperationAction.Defend(ship, operation.Muster));
            departed.Add(ship);
        }

        ImmutableArray<UnitId> stillSailing = [.. carriers.Where(ship => !departed.Contains(ship))];
        actions.AddRange(stillSailing.Where(ship => !facts.StoredOrders.ContainsKey(ship)).Select(ship => OperationAction.March(ship, operation.Muster)));
        return (actions, [.. units.Where(unit => !dropped.Contains(unit))], stillSailing);
    }

    /// <summary>Settles ships that cannot get home.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a stalled return cleanly: a ship that left the map loses its order, a ship where unloading is legal puts its cargo ashore to defend, and every ship stays where it is.</para>
    /// <para>When to use: When the stall watch reports a stall in the return phase.</para>
    /// <para>Expected outcome: The unload, defend and cancel actions for the ships and their cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="units">The troops that are still carried.</param>
    /// <param name="carriers">The ships that are still sailing.</param>
    private static List<OperationAction> StuckReturnActions(OperationFacts facts, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers)
    {
        List<OperationAction> actions = [];
        foreach (UnitId ship in carriers)
        {
            if (!facts.UnitHex.TryGetValue(ship, out HexCell hex))
            {
                actions.Add(OperationAction.Cancel(ship));
                continue;
            }

            if (facts.UnloadLegalAt(hex))
            {
                foreach (UnitId unit in units.Where(unit => facts.CarrierByCargo.TryGetValue(unit, out UnitId carrier) && carrier == ship))
                {
                    actions.Add(OperationAction.Unload(unit));
                    actions.Add(OperationAction.Defend(unit, hex));
                }
            }

            actions.Add(OperationAction.Defend(ship, hex));
        }

        return actions;
    }
}
