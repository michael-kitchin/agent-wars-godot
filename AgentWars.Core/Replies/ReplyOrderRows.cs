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
/// <para>Expected outcome: One <see cref="OrderEntry"/> for each row that is an object, in order. A row that is not an object is skipped, as the reference skips it.</para>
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
        }

        return entries.ToImmutable();
    }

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

    private static void AddCell(ImmutableDictionary<string, HexCell>.Builder cells, string? code, ReplyContext context)
    {
        if (code is not null && context.Codes.TryCell(code) is { } cell)
        {
            cells[code] = cell;
        }
    }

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

    private static OrderEntry Disembark(JsonObject row, string unit, ReplyContext context) =>
        DestinationCode(row) is { } code
            ? new OrderEntry.Disembark(unit, code, context.Codes.TryCell(code))
            : new OrderEntry.Dropped($"disembark {unit}: requires a destination hex code", "disembark", unit);

    private static OrderEntry Embark(JsonObject row, string unit)
    {
        string ship = JsValues.Trimmed(row["navalUnitId"]);
        return ship.Length > 0 ? new OrderEntry.Embark(unit, ship) : new OrderEntry.Dropped($"embark {unit}: requires navalUnitId", "embark", unit);
    }

    private static string? DestinationCode(JsonObject row) => JsValues.Text(row["destination"]) is { } code && Briefings.MapCodes.HasCodeShape(code) ? code : null;
}
