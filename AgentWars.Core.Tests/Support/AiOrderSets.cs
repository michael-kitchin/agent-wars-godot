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
}
