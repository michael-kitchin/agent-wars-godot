using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Splits grouped rows and reads the <c>orders</c> list.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>orderEntryNormalization.ts</c>, <c>envelopeOrderRows.ts</c> and <c>assignOrderHexParams.ts</c>, as far as they only read. What the reference does while it reads (running a standing order, clearing an embark mark, refusing cargo) is left to the step that applies the rows, which sees the rows in the order the model wrote them.</para>
/// <para>When to use: By <see cref="ReplyReader"/>.</para>
/// <para>Expected outcome: One <see cref="OrderEntry"/> for each row that is an object, in order. A row that is neither an object nor an array is skipped, as the reference skips it. An array is read as a row with no fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplyOrderRows
{
    /// <summary>Splits rows that name several units into one row for each unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>expandGroupedActorEntries</c>. A row with <c>unitIds</c> becomes one row each with <c>unitId</c> set and <c>unitIds</c> removed, taking the ID list when it holds a non-empty string, without repeats, else the single <c>unitId</c>.</para>
    /// <para>When to use: On orders, air strikes, ferries, air drops and missiles.</para>
    /// <para>Expected outcome: The rows in order. A row without any ID, and a value that is not an object, are kept as they are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The list as written, or null when the field is absent or not a list.</param>
    public static IReadOnlyList<JsonNode?> Expand(JsonNode? entries)
    {
        List<JsonNode?> output = [];
        if (entries is not JsonArray array)
        {
            return output;
        }

        foreach (JsonNode? raw in array)
        {
            if (raw is not JsonObject row)
            {
                output.Add(raw?.DeepClone());
                continue;
            }

            List<string> ids = ActorIds(row);
            if (ids.Count == 0)
            {
                output.Add(row.DeepClone());
                continue;
            }

            foreach (string id in ids)
            {
                JsonObject copy = (JsonObject)row.DeepClone();
                copy.Remove("unitIds");
                copy["unitId"] = id;
                output.Add(copy);
            }
        }

        return output;
    }

    /// <summary>Reads the <c>orders</c> list.</summary>
    /// <remarks>
    /// <para>Purpose: One entry for each row, with a reason for each row that cannot be applied however the match stands.</para>
    /// <para>When to use: Once for each reply, with the rows <see cref="Expand"/> gave.</para>
    /// <para>Expected outcome: The entries in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The expanded rows.</param>
    /// <param name="context">The match facts.</param>
    public static ImmutableArray<OrderEntry> Read(IReadOnlyList<JsonNode?> rows, ReplyContext context)
    {
        ImmutableArray<OrderEntry>.Builder entries = ImmutableArray.CreateBuilder<OrderEntry>();
        foreach (JsonNode? node in rows)
        {
            if (node is JsonObject row)
            {
                entries.Add(ReadRow(row, context));
            }
            else if (node is JsonArray)
            {
                // JavaScript counts an array as an object, so the reference reads it as a row with no fields.
                entries.Add(ReadRow([], context));
            }
        }

        return entries.ToImmutable();
    }

    /// <summary>Gets the units a row acts for.</summary>
    /// <remarks>
    /// <para>Purpose: A row may name many units in <c>unitIds</c>, or one in <c>unitId</c>. The single ID is used only when the list gives none.</para>
    /// <para>When to use: When the rows are expanded, one row for each unit.</para>
    /// <para>Expected outcome: The trimmed IDs without repeats, in order written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    private static List<string> ActorIds(JsonObject row)
    {
        List<string> ids = [];
        if (row["unitIds"] is JsonArray list)
        {
            foreach (JsonNode? item in list)
            {
                if (JsValues.Text(item) is { } text && ReplyJsonText.JsTrim(text).Length > 0 && !ids.Contains(ReplyJsonText.JsTrim(text), StringComparer.Ordinal))
                {
                    ids.Add(ReplyJsonText.JsTrim(text));
                }
            }
        }

        if (ids.Count == 0 && JsValues.Trimmed(row["unitId"]) is { Length: > 0 } single)
        {
            ids.Add(single);
        }

        return ids;
    }

    /// <summary>Reads one row by its action.</summary>
    /// <remarks>
    /// <para>Purpose: Needs a unit, then sends the row to the reader of its action. A row with no unit or an unknown action becomes a dropped entry with the reference's reason.</para>
    /// <para>When to use: By <see cref="Read"/>, once for each row.</para>
    /// <para>Expected outcome: The entry. In a battle, <c>cancel_order</c> is dropped, because tactical units have no standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="context">The match facts.</param>
    private static OrderEntry ReadRow(JsonObject row, ReplyContext context)
    {
        string? action = JsValues.Text(row["action"]);
        string unit = JsValues.Text(row["unitId"]) ?? string.Empty;
        if (unit.Length == 0)
        {
            return new OrderEntry.Dropped($"{JsValues.ShowField(row, "action")} entry dropped: requires unitId or unitIds", null, null);
        }

        return action switch
        {
            "assign_order" => Assign(row, unit, context),
            "cancel_order" => context.Tactical
                ? new OrderEntry.Dropped($"cancel_order {unit}: standing orders cannot be cancelled via tactical sub-unit ids this beat", action, unit)
                : new OrderEntry.CancelOrder(unit),
            "explicit_move" => Move(row, unit, context),
            "ranged_attack" => Ranged(row, unit, context),
            "transport_move" => Transport(row, unit, context),
            "disembark" => Disembark(row, unit, context),
            "embark" => Embark(row, unit),
            _ => new OrderEntry.Dropped($"{unit}: unknown action {JsValues.ShowField(row, "action")}", action, unit),
        };
    }

    /// <summary>Reads an <c>assign_order</c> row.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order object as written and resolves the hex codes it names (destination, defend hex and waypoints) to cells, so the application step can check them against the map.</para>
    /// <para>When to use: By <see cref="ReadRow"/> for that action.</para>
    /// <para>Expected outcome: An assign entry, or a dropped one in a battle, where standing orders cannot be given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="unit">The unit text of the row.</param>
    /// <param name="context">The match facts.</param>
    private static OrderEntry Assign(JsonObject row, string unit, ReplyContext context)
    {
        if (context.Tactical)
        {
            return new OrderEntry.Dropped($"assign_order {unit}: standing orders cannot be assigned to tactical sub-unit ids; use explicit_move / ranged_attack / air strikes this beat", "assign_order", unit);
        }

        JsonObject? order = row["order"] as JsonObject;
        ImmutableDictionary<string, HexCell>.Builder cells = ImmutableDictionary.CreateBuilder<string, HexCell>(StringComparer.Ordinal);
        if (order is not null)
        {
            foreach (string field in new[] { "destination", "defendHex" })
            {
                AddCell(cells, JsValues.Text(order[field]), context);
            }

            if (order["waypoints"] is JsonArray waypoints)
            {
                foreach (JsonNode? waypoint in waypoints)
                {
                    AddCell(cells, JsValues.Text(waypoint), context);
                }
            }
        }

        return new OrderEntry.AssignOrder(unit, order, cells.ToImmutable());
    }

    /// <summary>Adds a hex code from an assigned order to the lookup when it names a cell on this map.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the step that applies the order turn the model's text codes into cells without reading the map again.</para>
    /// <para>When to use: For the destination, the defend hex and each waypoint of an <c>assign_order</c> row.</para>
    /// <para>Expected outcome: The code is added to <paramref name="cells"/> with its cell. A missing code or one that is not on the map adds nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The builder that collects cells by the code the model wrote.</param>
    /// <param name="code">The code as written, or null when the field is absent.</param>
    /// <param name="context">The match facts, which resolve the code.</param>
    private static void AddCell(ImmutableDictionary<string, HexCell>.Builder cells, string? code, ReplyContext context)
    {
        if (code is not null && context.Codes.TryCell(code) is { } cell)
        {
            cells[code] = cell;
        }
    }

    /// <summary>Reads an <c>explicit_move</c> row.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the row names a destination that exists on this map, since no match state can fix a missing or unknown one.</para>
    /// <para>When to use: By <c>ReadRow</c> for the <c>explicit_move</c> action.</para>
    /// <para>Expected outcome: A move to the destination cell, or a dropped entry that says the destination is missing or not on this map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="unit">The unit ID of the row.</param>
    /// <param name="context">The match facts, which resolve the hex code.</param>
    private static OrderEntry Move(JsonObject row, string unit, ReplyContext context)
    {
        if (DestinationCode(row) is not { } code)
        {
            return new OrderEntry.Dropped($"explicit_move {unit}: requires a destination hex code", "explicit_move", unit);
        }

        return context.Codes.TryCell(code) is { } cell
            ? new OrderEntry.ExplicitMove(unit, cell)
            : new OrderEntry.Dropped($"explicit_move {unit}: destination {code} is not on this map", "explicit_move", unit);
    }

    /// <summary>Reads a <c>ranged_attack</c> row.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts exactly one target, either a hex code or a unit ID, and turns it into the cell to fire at, as the reference does.</para>
    /// <para>When to use: By <c>ReadRow</c> for the <c>ranged_attack</c> action.</para>
    /// <para>Expected outcome: A ranged attack on the target cell, or a dropped entry when both or neither target is given or the target cannot be resolved to a cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="unit">The unit ID of the firing unit.</param>
    /// <param name="context">The match facts, which resolve hex codes and unit IDs.</param>
    private static OrderEntry Ranged(JsonObject row, string unit, ReplyContext context)
    {
        string? hexCode = JsValues.Text(row["targetHexCode"]);
        string? target = JsValues.Text(row["targetUnitId"]);
        bool hasHex = hexCode is not null && Briefings.MapCodes.HasCodeShape(hexCode);
        bool hasUnit = target is not null && ReplyJsonText.JsTrim(target).Length > 0;
        if (hasHex == hasUnit)
        {
            return new OrderEntry.Dropped($"ranged_attack {unit}: requires exactly one of targetHexCode or targetUnitId", "ranged_attack", unit);
        }

        string text = hasHex ? hexCode! : ReplyJsonText.JsTrim(target!);
        HexCell? cell = Briefings.MapCodes.HasCodeShape(text) ? context.Codes.TryCell(text) : context.Find(text)?.Cell;
        return cell is { } found
            ? new OrderEntry.RangedAttack(unit, found)
            : new OrderEntry.Dropped($"ranged_attack {unit}: target {text} could not be resolved", "ranged_attack", unit);
    }

    /// <summary>Reads a <c>transport_move</c> row.</summary>
    /// <remarks>
    /// <para>Purpose: Checks what can be checked before the match is consulted: that a ship and a destination code are named, and that a known carrier is not an air unit or a non-naval unit.</para>
    /// <para>When to use: By <c>ReadRow</c> for the <c>transport_move</c> action.</para>
    /// <para>Expected outcome: A transport move holding the ship ID, the destination code and its cell (null when the code is not on the map), or a dropped entry with the reason. An unknown ship ID is kept for the step that applies the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="unit">The unit ID of the cargo.</param>
    /// <param name="context">The match facts, which find the carrier and resolve the code.</param>
    private static OrderEntry Transport(JsonObject row, string unit, ReplyContext context)
    {
        string ship = JsValues.Text(row["navalUnitId"]) ?? string.Empty;
        string? code = DestinationCode(row);
        if (ship.Length == 0 || code is null)
        {
            return new OrderEntry.Dropped($"transport_move {unit}: requires navalUnitId and a destination hex code", "transport_move", unit);
        }

        MatchUnit? carrier = context.Find(ship);
        if (carrier?.Id.Type == UnitType.Air)
        {
            return new OrderEntry.Dropped($"transport_move {unit}: an air unit ferries with ferryOrders", "transport_move", unit);
        }

        if (carrier is not null && carrier.Id.Type != UnitType.Naval)
        {
            return new OrderEntry.Dropped($"transport_move {unit}: {ship} is not a naval unit", "transport_move", unit);
        }

        return new OrderEntry.TransportMove(unit, ship, code, context.Codes.TryCell(code));
    }

    /// <summary>Reads a <c>disembark</c> row.</summary>
    /// <remarks>
    /// <para>Purpose: Requires a destination code of the right shape and keeps its cell, which is null when the code is not on this map, so the step that applies the row can say so.</para>
    /// <para>When to use: By <c>ReadRow</c> for the <c>disembark</c> action.</para>
    /// <para>Expected outcome: A disembark entry with the code and its cell, or a dropped entry when the destination is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="unit">The unit ID of the cargo.</param>
    /// <param name="context">The match facts, which resolve the hex code.</param>
    private static OrderEntry Disembark(JsonObject row, string unit, ReplyContext context) =>
        DestinationCode(row) is { } code
            ? new OrderEntry.Disembark(unit, code, context.Codes.TryCell(code))
            : new OrderEntry.Dropped($"disembark {unit}: requires a destination hex code", "disembark", unit);

    /// <summary>Reads an <c>embark</c> row.</summary>
    /// <remarks>
    /// <para>Purpose: Requires the naval unit to board, which is all that can be checked without the match state.</para>
    /// <para>When to use: By <c>ReadRow</c> for the <c>embark</c> action.</para>
    /// <para>Expected outcome: An embark entry with the trimmed ship ID, or a dropped entry when <c>navalUnitId</c> is empty or absent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="unit">The unit ID of the unit that boards.</param>
    private static OrderEntry Embark(JsonObject row, string unit)
    {
        string ship = JsValues.Trimmed(row["navalUnitId"]);
        return ship.Length > 0 ? new OrderEntry.Embark(unit, ship) : new OrderEntry.Dropped($"embark {unit}: requires navalUnitId", "embark", unit);
    }

    /// <summary>Reads the <c>destination</c> field of a row when it has the shape of a hex code.</summary>
    /// <remarks>
    /// <para>Purpose: Shares one check among the move, transport and disembark rows, so each treats a missing and a malformed destination alike.</para>
    /// <para>When to use: By the readers of rows that carry a destination.</para>
    /// <para>Expected outcome: The code as written, or null when the field is absent, not text or not shaped like a code. Whether the code is on this map is not checked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    private static string? DestinationCode(JsonObject row) => JsValues.Text(row["destination"]) is { } code && Briefings.MapCodes.HasCodeShape(code) ? code : null;
}
