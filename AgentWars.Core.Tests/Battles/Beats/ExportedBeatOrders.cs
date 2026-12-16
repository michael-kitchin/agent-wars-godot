using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Reads a party's draft of orders from an exported beat.</summary>
/// <remarks>
/// <para>Purpose: The export stores orders in the reference's field names. The tests of the beat phases need them as the port's order types.</para>
/// <para>When to use: By the tests that play an exported beat.</para>
/// <para>Expected outcome: A draft with every order list filled and the exit flag.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for an id or a cell the port cannot read.</para>
/// </remarks>
internal static class ExportedBeatOrders
{
    /// <summary>Reads one draft.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each order list of the draft.</para>
    /// <para>When to use: For each party of a beat.</para>
    /// <para>Expected outcome: The draft, or <see cref="BeatOrders.None"/> for a missing draft.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad value.</para>
    /// </remarks>
    /// <param name="draft">The draft, or a null or missing value.</param>
    public static BeatOrders Read(JsonElement? draft)
    {
        if (draft is not { ValueKind: JsonValueKind.Object } value)
        {
            return BeatOrders.None;
        }

        return new BeatOrders(
            [.. List(value, "movementOrders").Select(row => new BeatMove(Id(row, "unitId"), Cell(row, "toH3Index")))],
            [.. List(value, "rangedAttacks").Select(row => new BeatFire(Id(row, "unitId"), Cell(row, "targetH3Index")))],
            [.. List(value, "airStrikes").Select(row => new BeatStrike(Id(row, "unitId"), Cell(row, "targetH3Index"), Target(row)))],
            [.. List(value, "airDropOrders").Select(row => new BeatDrop(Id(row, "unitId"), Cell(row, "targetH3Index")))],
            [.. List(value, "ferryOrders").Select(row => new BeatFerry(Id(row, "unitId"), Cell(row, "destinationH3Index")))],
            [.. List(value, "embarkOrders").Select(row => new BeatEmbark(Id(row, "unitId"), Id(row, "navalUnitId")))],
            value.TryGetProperty("exitBattle", out JsonElement exit) && exit.ValueKind == JsonValueKind.True);
    }

    /// <summary>Lists the rows of one order list.</summary>
    /// <remarks>
    /// <para>Purpose: A draft may leave a list out.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The rows, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draft">The draft.</param>
    /// <param name="name">The list's field.</param>
    private static JsonElement[] List(JsonElement draft, string name) =>
        draft.TryGetProperty(name, out JsonElement rows) && rows.ValueKind == JsonValueKind.Array ? [.. rows.EnumerateArray()] : [];

    /// <summary>Reads a sub-unit id from a row.</summary>
    /// <remarks>
    /// <para>Purpose: Short access.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The id.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad id.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="name">The field.</param>
    private static SubUnitId Id(JsonElement row, string name) =>
        SubUnitId.TryParse(row.GetProperty(name).GetString()) ?? throw new InvalidDataException("Bad sub-unit in " + name);

    /// <summary>Reads a cell from a row.</summary>
    /// <remarks>
    /// <para>Purpose: Short access.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The cell.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a bad cell.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="name">The field.</param>
    private static HexCell Cell(JsonElement row, string name) => HexCell.Parse(row.GetProperty(name).GetString() ?? string.Empty);

    /// <summary>Reads the target type of a strike.</summary>
    /// <remarks>
    /// <para>Purpose: A strike names units, urban, airport or seaport.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The target type; units when the row has none.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static StrikeTarget Target(JsonElement row) =>
        row.TryGetProperty("targetType", out JsonElement name) ? Enum.Parse<StrikeTarget>(name.GetString() ?? "units", true) : StrikeTarget.Units;
}
