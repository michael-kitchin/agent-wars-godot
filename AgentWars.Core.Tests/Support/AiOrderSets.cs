using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the order sets that the reference exported for its commanders.</summary>
/// <remarks>
/// <para>Purpose: The export writes orders as the reference's own JSON, with one list for each kind of order, in the order the reference kept them.</para>
/// <para>When to use: By the tests that play an exported turn with a commander's complete orders.</para>
/// <para>Expected outcome: An order set that keeps every list in its exported order.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for an order that cannot be read.</para>
/// </remarks>
internal static class AiOrderSets
{
    /// <summary>Reads one seat's orders.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the seven lists of an exported order set into an <see cref="OrderSet"/> without sorting or merging them.</para>
    /// <para>When to use: For each seat of a <c>gather</c> step.</para>
    /// <para>Expected outcome: The order set.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an order that cannot be read.</para>
    /// </remarks>
    /// <param name="orders">The exported order object.</param>
    public static OrderSet SetOf(JsonElement orders)
    {
        static IEnumerable<JsonElement> Rows(JsonElement orders, string name) => orders.GetProperty(name).EnumerateArray();
        static HexCell Cell(JsonElement row, string column) => AiStates.Cell(row, column);
        return new OrderSet
        {
            Moves = [.. Rows(orders, "movementOrders").Select(row => new UnitMove(AiStates.Unit(row, "unitId"), Cell(row, "toH3Index")))],
            RangedAttacks = [.. Rows(orders, "rangedOrders").Select(row => new RangedAttack(AiStates.Unit(row, "unitId"), Cell(row, "targetH3Index")))],
            AirStrikes = [.. Rows(orders, "airStrikeOrders").Select(row => new AirStrike(AiStates.Unit(row, "unitId"), Cell(row, "targetH3Index"), RecordedOrderSets.TargetOf(AiStates.Text(row, "targetType"))))],
            Ferries = [.. Rows(orders, "ferryOrders").Select(row => new FerryOrder(AiStates.Unit(row, "unitId"), Cell(row, "destinationH3Index")))],
            Boardings = [.. Rows(orders, "embarkOrders").Select(row => new BoardingOrder(AiStates.Unit(row, "unitId"), AiStates.Unit(row, "navalUnitId")))],
            MissileLaunches = [.. Rows(orders, "missileLaunchOrders").Select(row => new MissileLaunch(AiStates.Unit(row, "unitId"), Cell(row, "targetH3Index")))],
            AirDrops = [.. Rows(orders, "airDropOrders").Select(row => new AirDropOrder(AiStates.Unit(row, "unitId"), Cell(row, "targetH3Index")))],
        };
    }

    /// <summary>Reads the plan that a successful consultation stored.</summary>
    /// <remarks>
    /// <para>Purpose: The answer of a consultation holds the seat's complete rows under the names the reply uses, and leaves a list out when it is empty.</para>
    /// <para>When to use: By the tests that gather the orders of a seat.</para>
    /// <para>Expected outcome: The order set of the answer.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="answer">The answer of the consultation.</param>
    public static OrderSet PlanOf(JsonElement answer)
    {
        static IEnumerable<JsonElement> Rows(JsonElement answer, string name) => answer.TryGetProperty(name, out JsonElement rows) ? rows.EnumerateArray() : [];
        return new OrderSet
        {
            Moves = [.. Rows(answer, "orders").Select(row => new UnitMove(AiStates.Unit(row, "unitId"), AiStates.Cell(row, "toH3Index")))],
            RangedAttacks = [.. Rows(answer, "rangedAttacks").Select(row => new RangedAttack(AiStates.Unit(row, "unitId"), AiStates.Cell(row, "targetH3Index")))],
            AirStrikes = [.. Rows(answer, "airStrikes").Select(row => new AirStrike(AiStates.Unit(row, "unitId"), AiStates.Cell(row, "targetH3Index"), RecordedOrderSets.TargetOf(AiStates.Text(row, "targetType"))))],
            Ferries = [.. Rows(answer, "ferryOrders").Select(row => new FerryOrder(AiStates.Unit(row, "unitId"), AiStates.Cell(row, "destinationH3Index")))],
            Boardings = [.. Rows(answer, "embarkOrders").Select(row => new BoardingOrder(AiStates.Unit(row, "unitId"), AiStates.Unit(row, "navalUnitId")))],
            MissileLaunches = [.. Rows(answer, "missileLaunches").Select(row => new MissileLaunch(AiStates.Unit(row, "unitId"), AiStates.Cell(row, "targetH3Index")))],
            AirDrops = [.. Rows(answer, "airDropOrders").Select(row => new AirDropOrder(AiStates.Unit(row, "unitId"), AiStates.Cell(row, "targetH3Index")))],
        };
    }

    /// <summary>Finds the plan that a seat's consultation stored on a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The orders of a seat are its last successful consultation of the turn, or none after a failed one.</para>
    /// <para>When to use: By the tests that gather the orders of a seat.</para>
    /// <para>Expected outcome: The order set of the answer, or null when no consultation of the turn succeeded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="seat">The exported seat name.</param>
    public static OrderSet? StoredPlan(ExportedAiMatch match, int turn, string seat) =>
        StoredStep(match, turn, seat) is { } step ? PlanOf(step.Json.GetProperty("answer")) : null;

    /// <summary>Finds the consultation step that stored a seat's plan on a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests that need the tables as they were when the plan was made the step they belong to.</para>
    /// <para>When to use: By <see cref="StoredPlan"/> and the tests that aim a plan again after a battle.</para>
    /// <para>Expected outcome: The seat's last successful strategic consultation of the turn, or null when none succeeded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="seat">The exported seat name.</param>
    public static ExportedAiStep? StoredStep(ExportedAiMatch match, int turn, string seat) =>
        match.Steps
            .Where(candidate => candidate.Kind == "consult" && candidate.Json.GetProperty("turn").GetInt32() == turn && candidate.Json.GetProperty("seat").GetString() == seat
                && !candidate.Json.TryGetProperty("beat", out _) // A consultation inside a battle has a beat and plans the battle, not the world map.
                && candidate.Json.GetProperty("answer").GetProperty("success").GetBoolean())
            .LastOrDefault();
}
