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
/// <param name="TurnNumber">The turn the step is for.</param>
/// <param name="UnitHex">The hex of each of the seat's units.</param>
/// <param name="CarrierByCargo">The carrier of each unit that is aboard.</param>
/// <param name="StoredOrders">The stored order of each unit that has one.</param>
/// <param name="ObjectiveIsEnemyCity">Whether the objective is a city the seat knows as an enemy's.</param>
/// <param name="ObjectiveIsOwn">Whether the seat holds the objective.</param>
/// <param name="ObjectiveHasEnemyUnit">Whether an enemy unit stands on the objective.</param>
/// <param name="ChooseLanding">Picks the landing hex nearest by sea from a hex, leaving one out, or null.</param>
/// <param name="ChooseReturnPort">Picks the port nearest by sea from a hex, or null.</param>
/// <param name="UnloadLegalAt">Whether cargo may go ashore on a hex.</param>
public sealed record OperationFacts(
    int TurnNumber,
    IReadOnlyDictionary<UnitId, HexCell> UnitHex,
    IReadOnlyDictionary<UnitId, UnitId> CarrierByCargo,
    IReadOnlyDictionary<UnitId, StoredOrderFact> StoredOrders,
    bool ObjectiveIsEnemyCity,
    bool ObjectiveIsOwn,
    bool ObjectiveHasEnemyUnit,
    Func<HexCell, HexCell?, HexCell?> ChooseLanding,
    Func<HexCell, HexCell?> ChooseReturnPort,
    Func<HexCell, bool> UnloadLegalAt);
