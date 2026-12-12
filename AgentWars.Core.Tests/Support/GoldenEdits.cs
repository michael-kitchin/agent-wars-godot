using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Turns one edit of an exported match into a seat edit.</summary>
/// <remarks>
/// <para>Purpose: The exported matches record each edit as plain data, such as an order assignment, a queue, a hire or a dismissal, with the refusal text when the reference refused it. This class builds the matching <see cref="SeatEdit"/>, applies it with <see cref="SeatEdits"/> and returns the new state and the refusal.</para>
/// <para>When to use: In the whole-turn parity tests.</para>
/// <para>Expected outcome: The state after the edit and the text of its refusal, or null.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for an edit this class does not know.</para>
/// </remarks>
public static class GoldenEdits
{
    /// <summary>Applies one edit.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the edit by its kind.</para>
    /// <para>When to use: In the whole-turn parity tests.</para>
    /// <para>Expected outcome: The new state, which is the old one when the edit was refused, and the refusal.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that made the edit.</param>
    /// <param name="edit">The recorded edit.</param>
    public static (MatchState State, string? Refusal) Apply(GameMap map, MatchState state, SeatId seat, JsonElement edit)
    {
        string kind = edit.GetProperty("edit").GetString() ?? string.Empty;
        SeatEdit seatEdit = kind switch
        {
            "assignOrder" => Order(edit),
            "cancelOrder" => new CancelOrderEdit(Unit(edit)),
            "setQueue" => new SetQueueEdit(Cell(edit, "hex") ?? throw new InvalidDataException("No hex"),
                [.. edit.GetProperty("entries").EnumerateArray().Select(row => new QueueEntry(Item(row.GetProperty("unitType").GetString()), row.GetProperty("count").GetInt32()))]),
            "keepBuilding" => new KeepBuildingEdit(Cell(edit, "hex") ?? throw new InvalidDataException("No hex"), edit.GetProperty("on").GetBoolean()),
            "hire" => Hire(state, edit),
            "removeHire" => new RemoveHireEdit(state.Seats.First(candidate => candidate.Id == seat).HireOrders.Max(order => order.Number)),
            "dismiss" => new DismissMercenaryEdit(Unit(edit)),
            _ => throw new InvalidDataException("Unknown edit " + kind),
        };
        EditResult result = SeatEdits.Apply(map, state, seat, seatEdit);
        return (result.State, result.Refusal);
    }

    /// <summary>Reads the unit of an edit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the mapping short.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad ID.</para>
    /// </remarks>
    /// <param name="edit">The recorded edit.</param>
    private static UnitId Unit(JsonElement edit) => UnitId.TryParse(edit.GetProperty("unit").GetString()) ?? throw new InvalidDataException("Bad unit in " + edit);

    /// <summary>Reads an optional hex of an edit.</summary>
    /// <remarks>
    /// <para>Purpose: A recorded edit holds a hex as text, or null.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The hex, or null when the field is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The recorded edit.</param>
    /// <param name="name">The field name.</param>
    private static HexCell? Cell(JsonElement edit, string name) =>
        edit.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? HexCell.Parse(value.GetString() ?? string.Empty) : null;

    /// <summary>Builds the order edit.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the recorded order kinds and fields.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The recorded edit.</param>
    private static AssignOrderEdit Order(JsonElement edit)
    {
        StandingOrderType type = edit.GetProperty("type").GetString() switch
        {
            "march" => StandingOrderType.March,
            "defend" => StandingOrderType.Defend,
            "patrol" => StandingOrderType.Patrol,
            "pursue" => StandingOrderType.Pursue,
            _ => StandingOrderType.HoldFire,
        };
        ImmutableArray<HexCell> waypoints = edit.TryGetProperty("waypoints", out JsonElement list) ? [.. list.EnumerateArray().Select(cell => HexCell.Parse(cell.GetString() ?? string.Empty))] : [];
        UnitId? target = edit.TryGetProperty("targetUnitId", out JsonElement targetUnit) ? UnitId.TryParse(targetUnit.GetString()) : null;
        return new AssignOrderEdit(Unit(edit), type, Cell(edit, "destination") ?? Cell(edit, "defendHex"), target, null, waypoints, null);
    }

    /// <summary>Builds the hire edit.</summary>
    /// <remarks>
    /// <para>Purpose: A rehire records only the unit, so its hex and type come from the match.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The edit.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when a rehired unit is not in the match.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="edit">The recorded edit.</param>
    private static PlaceHireEdit Hire(MatchState state, JsonElement edit)
    {
        if (edit.GetProperty("kind").GetString() == "raise")
        {
            return new PlaceHireEdit(HireKind.Raise, Cell(edit, "h3Index") ?? throw new InvalidDataException("No hex"), Enum.Parse<UnitType>(edit.GetProperty("unitType").GetString() ?? string.Empty, true), edit.GetProperty("count").GetInt32(), null);
        }

        UnitId id = UnitId.TryParse(edit.GetProperty("unitId").GetString()) ?? throw new InvalidDataException("Bad unit");
        MatchUnit unit = state.Units.FirstOrDefault(candidate => candidate.Id == id) ?? throw new InvalidDataException("The rehired unit is not in the match: " + id);
        return new PlaceHireEdit(HireKind.Rehire, unit.Cell, unit.Type, 1, id);
    }

    /// <summary>Finds the build item with a recorded name.</summary>
    /// <remarks>
    /// <para>Purpose: A recorded queue names its items as text.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The item.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The recorded name.</param>
    private static QueueItem Item(string? name) =>
        Enum.GetValues<QueueItem>().FirstOrDefault(item => string.Equals(BuildRules.ItemName(item), name, StringComparison.Ordinal), (QueueItem)(-1)) is var found && Enum.IsDefined(found) ? found : throw new InvalidDataException("Bad item " + name);
}
