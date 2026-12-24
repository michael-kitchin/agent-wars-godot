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
    /// <summary>The number of the turn that the step is planned for.</summary>
    /// <remarks>
    /// <para>Purpose: Measures how long an operation has been in its phase and whether its launch is this turn.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the match; read by <see cref="AirOperationAdvance"/>.</para>
    /// <para>Expected outcome: A turn number of the match, starting at 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnNumber { get; init; }

    /// <summary>The hex of each of the seat's own units.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a step whether a member of the operation still exists and where its carrier stands.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the commander's view; read by <see cref="AirOperationAdvance"/> and <see cref="SeaOperationAdvance"/>.</para>
    /// <para>Expected outcome: One entry for each unit the seat owns; a unit that is missing has been lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<UnitId, HexCell> UnitHex { get; init; }

    /// <summary>The carrier of each of the seat's units that is aboard another.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a step which cargo is already loaded on which ship or aircraft.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the units that have a carrier; read by <see cref="AirOperationAdvance"/> and <see cref="SeaOperationAdvance"/>.</para>
    /// <para>Expected outcome: Keys are the cargo and values the carrier; a unit that is not aboard has no entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<UnitId, UnitId> CarrierByCargo { get; init; }

    /// <summary>The stored standing order of each of the seat's units that has one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a step skip an order that the unit already holds and spot one that the operation did not give.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the live match when one is given, else from the view; read by <see cref="AirOperationAdvance"/> and <see cref="SeaOperationAdvance"/>.</para>
    /// <para>Expected outcome: A unit with no standing order has no entry; the hex of an order is set only for March and Defend.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<UnitId, StoredOrderFact> StoredOrders { get; init; }

    /// <summary>Whether the objective is a city that the seat knows as an enemy's.</summary>
    /// <remarks>
    /// <para>Purpose: With <see cref="ObjectiveIsOwn"/>, decides whether the objective is still worth reaching or the operation is called off.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the cities that the seat knows; read by <see cref="AirOperationAdvance"/> and <see cref="SeaOperationAdvance"/>.</para>
    /// <para>Expected outcome: False when the objective is not a known enemy city, including when the seat took it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ObjectiveIsEnemyCity { get; init; }

    /// <summary>Whether the seat controls the objective hex.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether an air drop lands on a held hex and, with <see cref="ObjectiveIsEnemyCity"/>, whether the objective is gone.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the match's control; read by <see cref="AirOperationAdvance"/> and <see cref="SeaOperationAdvance"/>.</para>
    /// <para>Expected outcome: True only when the seat itself holds the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ObjectiveIsOwn { get; init; }

    /// <summary>Whether a unit of another owner, Neutral included, stands on the objective in the seat's view.</summary>
    /// <remarks>
    /// <para>Purpose: Makes an air drop on the objective illegal.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the commander's view; read by <see cref="AirOperationAdvance"/>.</para>
    /// <para>Expected outcome: False when the view shows no unit of another owner on the objective hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ObjectiveHasEnemyUnit { get; init; }

    /// <summary>A function that picks the landing hex nearest by sea from a hex, leaving one hex out.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a sea operation choose or re-pick its landing without the terrain code.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/>, from the campaign's landings or the objective's landing hexes; called by <see cref="SeaOperationMuster"/> and <see cref="SeaOperationAdvance"/>.</para>
    /// <para>Expected outcome: The landing with the fewest sailing turns, ties broken by hex order; null when none can be reached. The second argument is the hex to leave out, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, HexCell?, HexCell?> ChooseLanding { get; init; }

    /// <summary>A function that picks the seat's port nearest by sea from a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a sea operation the port its ships sail back to.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/>; called by <see cref="SeaOperationAdvance"/>.</para>
    /// <para>Expected outcome: A held hex where ships may enter and cargo may go ashore, among the nearest few; null when none can be reached, and the caller then uses the muster hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, HexCell?> ChooseReturnPort { get; init; }

    /// <summary>A function that says whether cargo may go ashore on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a returning sea operation find a hex where its cargo can land.</para>
    /// <para>When to use: Set by <see cref="OperationFactsBuilder.Build"/> from the terrain's landing rule; called by <see cref="SeaOperationReturn"/>.</para>
    /// <para>Expected outcome: True when units may leave a ship onto the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, bool> UnloadLegalAt { get; init; }
}
