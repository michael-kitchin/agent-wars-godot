using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the order lists of the recorded and exported turns.</summary>
/// <remarks>
/// <para>Purpose: Both kinds of file list each owner's moves, ranged attacks, strikes, ferries, launches and drops in the same form.</para>
/// <para>When to use: By the tests that replay or check the orders of a turn.</para>
/// <para>Expected outcome: An order set that keeps the order of every list.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown strike target.</para>
/// </remarks>
internal static class RecordedOrderSets
{
    /// <summary>Reads the lists of one owner's orders.</summary>
    /// <remarks>
    /// <para>Purpose: The files list moves, ranged, strikes, ferries, launches and drops.</para>
    /// <para>When to use: For each owner row of a turn.</para>
    /// <para>Expected outcome: The order set.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown strike target.</para>
    /// </remarks>
    /// <param name="orders">The owner's order object.</param>
    public static OrderSet SetOf(JsonElement orders)
    {
        static IEnumerable<JsonElement> Rows(JsonElement orders, string name) => orders.GetProperty(name).EnumerateArray();
        static HexCell Cell(JsonElement row) => HexCell.Parse(row[1].GetString() ?? string.Empty);
        return new OrderSet
        {
            Moves = [.. Rows(orders, "moves").Select(row => new UnitMove(CombatStates.Id(row[0]), Cell(row)))],
            RangedAttacks = [.. Rows(orders, "ranged").Select(row => new RangedAttack(CombatStates.Id(row[0]), Cell(row)))],
            AirStrikes = [.. Rows(orders, "strikes").Select(row => new AirStrike(CombatStates.Id(row[0]), Cell(row), TargetOf(row[2].GetString())))],
            Ferries = [.. Rows(orders, "ferries").Select(row => new FerryOrder(CombatStates.Id(row[0]), Cell(row)))],
            AirDrops = [.. Rows(orders, "drops").Select(row => new AirDropOrder(CombatStates.Id(row[0]), Cell(row)))],
            MissileLaunches = [.. Rows(orders, "launches").Select(row => new MissileLaunch(CombatStates.Id(row[0]), Cell(row)))],
        };
    }

    /// <summary>Reads the name of a strike target.</summary>
    /// <remarks>
    /// <para>Purpose: The files write units, urban, airport and seaport.</para>
    /// <para>When to use: By <see cref="SetOf"/> and the tests that compare dice.</para>
    /// <para>Expected outcome: The target.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public static StrikeTarget TargetOf(string? name) => name switch
    {
        "units" => StrikeTarget.Units,
        "urban" => StrikeTarget.Urban,
        "airport" => StrikeTarget.Airport,
        "seaport" => StrikeTarget.Seaport,
        _ => throw new InvalidDataException("Bad strike target " + name),
    };
}
