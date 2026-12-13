using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Finds the units that operations hold.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>operationForce.ts</c>: which units and carriers an operation owns, and which operation carries a unit.</para>
/// <para>When to use: When units are listed, assessed or picked for a new operation.</para>
/// <para>Expected outcome: Plain sets and records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationForce
{
    /// <summary>Lists every unit and carrier that operations hold.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>operationForceIds</c>.</para>
    /// <para>When to use: When free units are picked.</para>
    /// <para>Expected outcome: The ids of every unit and carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operations">The operations.</param>
    public static IReadOnlySet<UnitId> ForceIds(IEnumerable<Operation> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        return operations.SelectMany(operation => operation.Units.Concat(operation.Carriers)).ToHashSet();
    }

    /// <summary>Finds the operation that carries a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>operationCarryingUnit</c>: the first operation that lists the unit and the carrier both.</para>
    /// <para>When to use: When a unit aboard a carrier is described.</para>
    /// <para>Expected outcome: The cargo record, or null when the unit is not aboard or no operation holds both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operations">The seat's operations.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="carrier">The carrier the unit is aboard, if any.</param>
    public static OperationCargo? CarryingUnit(IEnumerable<Operation> operations, UnitId unit, UnitId? carrier)
    {
        ArgumentNullException.ThrowIfNull(operations);
        GameLog.Trace("Looking for the operation that carries {0}", unit);
        if (carrier is not { } aboard)
        {
            return null;
        }

        Operation? match = operations.FirstOrDefault(operation => operation.Units.Contains(unit) && operation.Carriers.Contains(aboard));
        return match is null ? null : new OperationCargo(match.Id, match.Method, aboard);
    }

    /// <summary>Finds the operation that carries a unit of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>createOperationCargoLookup</c>. The reference reads the transport table of its database, and the port reads the unit's carrier from the match.</para>
    /// <para>When to use: When a unit is described to a commander.</para>
    /// <para>Expected outcome: The cargo record, or null when the unit is not aboard a ship of an operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operations">The seat's operations.</param>
    /// <param name="unit">The unit, as the match holds it.</param>
    public static OperationCargo? CargoOf(IEnumerable<Operation> operations, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.Carrier is { } carrier && carrier.Type == UnitType.Naval ? CarryingUnit(operations, unit.Id, carrier) : null;
    }
}
