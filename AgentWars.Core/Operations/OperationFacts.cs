using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>The facts of the match that one step of an operation reads.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OperationFacts</c>: where the seat's units are, what carries what, the stored orders, what the objective is and the three choices that need terrain. The unit types are those of the unit IDs.</para>
/// <para>When to use: Built by <see cref="OperationFactsBuilder"/>, or by a test, for each step.</para>
/// <para>Expected outcome: A record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OperationFacts
{
    /// <summary>The turn the step is for.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the turn the step is for.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnNumber { get; init; }

    /// <summary>The hex of each of the seat's units.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex of each of the seat's units.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<UnitId, HexCell> UnitHex { get; init; }

    /// <summary>The carrier of each unit that is aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the carrier of each unit that is aboard.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<UnitId, UnitId> CarrierByCargo { get; init; }

    /// <summary>The stored order of each unit that has one.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the stored order of each unit that has one.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<UnitId, StoredOrderFact> StoredOrders { get; init; }

    /// <summary>Whether the objective is a city the seat knows as an enemy's.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the objective is a city the seat knows as an enemy's.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ObjectiveIsEnemyCity { get; init; }

    /// <summary>Whether the seat holds the objective.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat holds the objective.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ObjectiveIsOwn { get; init; }

    /// <summary>Whether an enemy unit stands on the objective.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether an enemy unit stands on the objective.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ObjectiveHasEnemyUnit { get; init; }

    /// <summary>Picks the landing hex nearest by sea from a hex, leaving one out, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies picks the landing hex nearest by sea from a hex, leaving one out, or null.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, HexCell?, HexCell?> ChooseLanding { get; init; }

    /// <summary>Picks the port nearest by sea from a hex, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies picks the port nearest by sea from a hex, or null.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, HexCell?> ChooseReturnPort { get; init; }

    /// <summary>Whether cargo may go ashore on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether cargo may go ashore on a hex.</para>
    /// <para>When to use: Set it when a <see cref="OperationFacts"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, bool> UnloadLegalAt { get; init; }
}
