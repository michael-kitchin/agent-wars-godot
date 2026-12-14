using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Reads the rows of air strikes, ferries, air drops and missile launches.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>normalizeOrderEntries</c>, <c>normalizeAirStrikeOrders</c>, <c>normalizeFerryOrders</c>, <c>normalizeAirDropOrders</c> and <c>normalizeMissileLaunchOrders</c>. A row that is not an object, or lacks a field, is dropped with a fixed reason and the rest are kept.</para>
/// <para>When to use: By <see cref="ReplyReader"/>, on rows that <see cref="ReplyOrderRows.Expand"/> has split.</para>
/// <para>Expected outcome: The kept rows and the reasons, both in the order written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplyRows
{
    private const string AirStrikeInvalid = "airStrikes entry dropped: requires unitId, targetType, and exactly one of targetHexCode or targetUnitId.";
    private const string FerryInvalid = "ferryOrders entry dropped: requires unitId and valid destination hex code.";
    private const string AirDropInvalid = "airDrops entry dropped: requires unitId and valid destination hex code.";
    private const string MissileInvalid = "missileLaunches entry dropped: requires unitId and a valid targetHexCode.";
    private const string MissileInBattle = "missileLaunches dropped: missiles cannot launch during a battle.";

    /// <summary>Reads the air strike rows.</summary>
    /// <remarks>
    /// <para>Purpose: A row needs a unit, a target type from units, urban, airport and seaport, and exactly one of a hex code or a unit to strike. A unit target is found among the units the seat may see.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The rows and the drop reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The expanded rows.</param>
    /// <param name="context">The match facts.</param>
    public static (ImmutableArray<AirStrikeRow> Rows, ImmutableArray<string> Drops) AirStrikes(IReadOnlyList<JsonNode?> entries, ReplyContext context) =>
        Normalize(entries, "airStrikes entry dropped: expected object.", AirStrikeInvalid, row => AirStrike(row, context));

    /// <summary>Reads the ferry rows.</summary>
    /// <remarks>
    /// <para>Purpose: A row needs a unit and a destination hex code on the map.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The rows and the drop reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The expanded rows.</param>
    /// <param name="context">The match facts.</param>
    public static (ImmutableArray<UnitCellRow> Rows, ImmutableArray<string> Drops) Ferries(IReadOnlyList<JsonNode?> entries, ReplyContext context) =>
        Normalize(entries, "ferryOrders entry dropped: expected object.", FerryInvalid, row => ByDestination(row, context));

    /// <summary>Reads the air drop rows.</summary>
    /// <remarks>
    /// <para>Purpose: A row needs a unit and a destination hex code on the map, as a ferry does.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The rows and the drop reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The expanded rows.</param>
    /// <param name="context">The match facts.</param>
    public static (ImmutableArray<UnitCellRow> Rows, ImmutableArray<string> Drops) AirDrops(IReadOnlyList<JsonNode?> entries, ReplyContext context) =>
        Normalize(entries, "airDrops entry dropped: expected object.", AirDropInvalid, row => ByDestination(row, context));

    /// <summary>Reads the missile launch rows.</summary>
    /// <remarks>
    /// <para>Purpose: A row needs a unit and a target hex code on the map. In a battle every row is refused with one reason, and only when rows were given.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The rows and the drop reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The expanded rows.</param>
    /// <param name="context">The match facts.</param>
    public static (ImmutableArray<UnitCellRow> Rows, ImmutableArray<string> Drops) Missiles(IReadOnlyList<JsonNode?> entries, ReplyContext context)
    {
        if (context.Tactical)
        {
            return ([], entries.Count > 0 ? [MissileInBattle] : []);
        }

        return Normalize(entries, "missileLaunches entry dropped: expected object.", MissileInvalid, row =>
        {
            string unit = JsValues.Trimmed(row["unitId"]);
            string code = JsValues.Trimmed(row["targetHexCode"]);
            return unit.Length > 0 && context.Codes.TryCell(code) is { } cell ? new UnitCellRow(unit, cell) : null;
        });
    }

    private static UnitCellRow? ByDestination(JsonObject row, ReplyContext context)
    {
        string unit = JsValues.Trimmed(row["unitId"]);
        return JsValues.Text(row["destination"]) is { } code && unit.Length > 0 && context.Codes.TryCell(code) is { } cell ? new UnitCellRow(unit, cell) : null;
    }

    private static AirStrikeRow? AirStrike(JsonObject row, ReplyContext context)
    {
        string unit = JsValues.Trimmed(row["unitId"]);
        StrikeTarget? type = TargetType(JsValues.Trimmed(row["targetType"]).ToLowerInvariant());
        string? hexCode = JsValues.Text(row["targetHexCode"]);
        string? target = JsValues.Text(row["targetUnitId"]);
        bool hasHex = hexCode is not null && Briefings.MapCodes.HasCodeShape(hexCode);
        bool hasUnit = target is not null && ReplyJsonText.JsTrim(target).Length > 0;
        if (hasHex == hasUnit)
        {
            return null;
        }

        HexCell? cell = hasHex ? context.Codes.TryCell(hexCode) : context.Find(ReplyJsonText.JsTrim(target!))?.Cell;
        return unit.Length > 0 && type is { } kind && cell is { } found ? new AirStrikeRow(unit, found, kind) : null;
    }

    private static StrikeTarget? TargetType(string text) => text switch
    {
        "units" => StrikeTarget.Units,
        "urban" => StrikeTarget.Urban,
        "airport" => StrikeTarget.Airport,
        "seaport" => StrikeTarget.Seaport,
        _ => null,
    };

    private static (ImmutableArray<T> Rows, ImmutableArray<string> Drops) Normalize<T>(IReadOnlyList<JsonNode?> entries, string notObject, string invalid, Func<JsonObject, T?> readOne)
        where T : class
    {
        ImmutableArray<T>.Builder rows = ImmutableArray.CreateBuilder<T>();
        ImmutableArray<string>.Builder drops = ImmutableArray.CreateBuilder<string>();
        foreach (JsonNode? entry in entries)
        {
            JsonObject? row = entry as JsonObject ?? (entry is JsonArray ? [] : null);
            if (row is null)
            {
                drops.Add(notObject);
            }
            else if (readOne(row) is { } item)
            {
                rows.Add(item);
            }
            else
            {
                drops.Add(invalid);
            }
        }

        return (rows.ToImmutable(), drops.ToImmutable());
    }
}
