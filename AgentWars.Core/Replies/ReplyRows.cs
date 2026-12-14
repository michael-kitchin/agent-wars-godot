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
    /// <summary>The reason given for an air strike row that lacks a required field.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fixed text, which the model reads in its next briefing.</para>
    /// <para>When to use: When an air strike row has no unit, no usable target type, or not exactly one target.</para>
    /// <para>Expected outcome: The same text for every such row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AirStrikeInvalid = "airStrikes entry dropped: requires unitId, targetType, and exactly one of targetHexCode or targetUnitId.";

    /// <summary>The reason given for a ferry row that lacks a unit or a valid destination.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fixed text, which the model reads in its next briefing.</para>
    /// <para>When to use: When a ferry row has no unit or its destination is not a code on the map.</para>
    /// <para>Expected outcome: The same text for every such row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FerryInvalid = "ferryOrders entry dropped: requires unitId and valid destination hex code.";

    /// <summary>The reason given for an air drop row that lacks a unit or a valid destination.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fixed text, which the model reads in its next briefing.</para>
    /// <para>When to use: When an air drop row has no unit or its destination is not a code on the map.</para>
    /// <para>Expected outcome: The same text for every such row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AirDropInvalid = "airDrops entry dropped: requires unitId and valid destination hex code.";

    /// <summary>The reason given for a missile launch row that lacks a unit or a valid target.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fixed text, which the model reads in its next briefing.</para>
    /// <para>When to use: When a missile row has no unit or its target code is not on the map.</para>
    /// <para>Expected outcome: The same text for every such row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MissileInvalid = "missileLaunches entry dropped: requires unitId and a valid targetHexCode.";

    /// <summary>The reason given when a battle reply carries missile launches.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles cannot launch during a battle, and the reference says so once instead of once for each row.</para>
    /// <para>When to use: By <see cref="Missiles"/> when the context is tactical and rows were given.</para>
    /// <para>Expected outcome: The single reason that replaces all the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Reads a row that names a unit and a destination hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ferry and air drop rows have the same fields, so one reader serves both.</para>
    /// <para>When to use: As the row reader that <c>Normalize</c> calls for ferries and air drops.</para>
    /// <para>Expected outcome: The unit and the cell of the destination, or null when the unit is empty or the destination is not a code on this map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="context">The match facts, which resolve the code.</param>
    private static UnitCellRow? ByDestination(JsonObject row, ReplyContext context)
    {
        string unit = JsValues.Trimmed(row["unitId"]);
        return JsValues.Text(row["destination"]) is { } code && unit.Length > 0 && context.Codes.TryCell(code) is { } cell ? new UnitCellRow(unit, cell) : null;
    }

    /// <summary>Reads one air strike row.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the checks of the reference: a unit, a known target type, and exactly one target, a hex code or a unit the seat can see, which becomes the hex to strike.</para>
    /// <para>When to use: As the row reader that <c>Normalize</c> calls for air strikes.</para>
    /// <para>Expected outcome: The strike row, or null when a field is missing, both or neither target is given, or the target cannot be resolved to a cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="context">The match facts, which resolve hex codes and unit IDs.</param>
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

    /// <summary>Names the kind of target of an air strike from its text.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the model to the four target types the reference allows.</para>
    /// <para>When to use: When reading an air strike row, with the text already trimmed and lowercased.</para>
    /// <para>Expected outcome: Units, urban, airport or seaport, or null for any other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The target type as written, in lowercase.</param>
    private static StrikeTarget? TargetType(string text) => text switch
    {
        "units" => StrikeTarget.Units,
        "urban" => StrikeTarget.Urban,
        "airport" => StrikeTarget.Airport,
        "seaport" => StrikeTarget.Seaport,
        _ => null,
    };

    /// <summary>Runs a row reader over a list and collects the rows and the drop reasons.</summary>
    /// <remarks>
    /// <para>Purpose: The four kinds of row differ only in their fields and reasons, so the loop is shared. An array counts as an object with no fields, as in JavaScript.</para>
    /// <para>When to use: By each of the public readers.</para>
    /// <para>Expected outcome: The rows the reader accepted, and one reason for each entry dropped, both in the order written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The kind of row.</typeparam>
    /// <param name="entries">The expanded rows.</param>
    /// <param name="notObject">The reason for an entry that is not an object.</param>
    /// <param name="invalid">The reason for an object the reader refuses.</param>
    /// <param name="readOne">Reads one object, returning null when it lacks a field.</param>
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
