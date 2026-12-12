using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Turns one edit of an exported match into a call on the core.</summary>
/// <remarks>
/// <para>Purpose: The exported matches record each edit as plain data, such as an order assignment, a queue, a hire or a dismissal, with the refusal text when the reference refused it. This class applies it to a state and returns the new state and the refusal.</para>
/// <para>When to use: In the whole-turn parity tests.</para>
/// <para>Expected outcome: The state after the edit and the text of its refusal, or null.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for an edit this class does not know.</para>
/// </remarks>
public static class GoldenEdits
{
    /// <summary>The hexes with rubble, which no rule creates yet.</summary>
    /// <remarks>
    /// <para>Purpose: Queue edits take the set of hexes that air strikes destroyed.</para>
    /// <para>When to use: In <see cref="Apply"/>.</para>
    /// <para>Expected outcome: Empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<HexCell> NoRubble = [];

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
        return kind switch
        {
            "assignOrder" => Order(map, state, seat, edit),
            "cancelOrder" => Unwrap(state, StandingOrderAssignment.Cancel(state, Owner.Of(seat), Unit(edit))),
            "setQueue" => Queue(map, state, seat, edit),
            "keepBuilding" => Keep(map, state, seat, edit),
            "hire" => Hire(map, state, seat, edit),
            "removeHire" => RemoveLast(state, seat),
            "dismiss" => Dismiss(map, state, seat, edit),
            _ => throw new InvalidDataException("Unknown edit " + kind),
        };
    }

    /// <summary>Reads the unit of an edit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the other methods short.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    private static UnitId Unit(JsonElement edit) => UnitId.TryParse(edit.GetProperty("unit").GetString()) ?? throw new InvalidDataException("Bad unit in " + edit);

    /// <summary>Reads a hex that an edit names.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the other methods short.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The hex, or null when the property is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="name">The property.</param>
    private static HexCell? Cell(JsonElement edit, string name) =>
        edit.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? HexCell.Parse(value.GetString() ?? string.Empty) : null;

    /// <summary>Gives the state and refusal of a state change.</summary>
    /// <remarks>
    /// <para>Purpose: A refused change leaves the state as it was.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The state before.</param>
    /// <param name="change">The change.</param>
    private static (MatchState State, string? Refusal) Unwrap(MatchState before, StateChange change) => (change.State ?? before, change.Refusal);

    /// <summary>Assigns a standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the recorded type, destination, defend hex, waypoints and target.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="edit">The edit.</param>
    private static (MatchState State, string? Refusal) Order(GameMap map, MatchState state, SeatId seat, JsonElement edit)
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
        var request = new StandingOrderRequest(Unit(edit), type)
        {
            Target = Cell(edit, "destination") ?? Cell(edit, "defendHex"),
            Waypoints = waypoints,
            TargetUnit = edit.TryGetProperty("targetUnitId", out JsonElement target) ? UnitId.TryParse(target.GetString()) : null,
        };
        return Unwrap(state, StandingOrderAssignment.Assign(map, state, Owner.Of(seat), request));
    }

    /// <summary>Sets a queue.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the recorded entries to queue entries. The reference reports the reason of the first skipped entry when it keeps no refusal.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="edit">The edit.</param>
    private static (MatchState State, string? Refusal) Queue(GameMap map, MatchState state, SeatId seat, JsonElement edit)
    {
        ImmutableArray<QueueEntry> entries = [.. edit.GetProperty("entries").EnumerateArray().Select(row => new QueueEntry(Item(row.GetProperty("unitType").GetString()), row.GetProperty("count").GetInt32()))];
        BuildQueueEditResult result = BuildQueueEdits.SetQueue(map, state, seat, Cell(edit, "hex") ?? throw new InvalidDataException("No hex"), entries, NoRubble);
        return (result.State, result.Refusal ?? (result.Skipped.IsDefaultOrEmpty ? null : result.Skipped[0].Reason));
    }

    /// <summary>Turns keep building on or off.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the recorded flag.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="edit">The edit.</param>
    private static (MatchState State, string? Refusal) Keep(GameMap map, MatchState state, SeatId seat, JsonElement edit)
    {
        BuildQueueEditResult result = BuildQueueEdits.SetKeepBuilding(map, state, seat, Cell(edit, "hex") ?? throw new InvalidDataException("No hex"), edit.GetProperty("on").GetBoolean());
        return (result.State, result.Refusal ?? (result.Skipped.IsDefaultOrEmpty ? null : result.Skipped[0].Reason));
    }

    /// <summary>Places a hire order.</summary>
    /// <remarks>
    /// <para>Purpose: A raise names the hex, type and count. A rehire names only the Neutral unit, so its hex and type come from the unit.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="edit">The edit.</param>
    private static (MatchState State, string? Refusal) Hire(GameMap map, MatchState state, SeatId seat, JsonElement edit)
    {
        HireRequest request;
        if (edit.GetProperty("kind").GetString() == "raise")
        {
            request = new HireRequest(HireKind.Raise, Cell(edit, "h3Index") ?? throw new InvalidDataException("No hex"), Enum.Parse<UnitType>(edit.GetProperty("unitType").GetString() ?? string.Empty, true), edit.GetProperty("count").GetInt32(), null);
        }
        else
        {
            UnitId id = UnitId.TryParse(edit.GetProperty("unitId").GetString()) ?? throw new InvalidDataException("Bad unit");
            MatchUnit unit = state.Units.FirstOrDefault(candidate => candidate.Id == id) ?? throw new InvalidDataException("The rehired unit is not in the match: " + id);
            request = new HireRequest(HireKind.Rehire, unit.Cell, unit.Type, 1, id);
        }

        HireResult result = HireOrders.Place(map, state, seat, request);
        return (result.State, result.Refusal);
    }

    /// <summary>Removes the seat's most recent hire order.</summary>
    /// <remarks>
    /// <para>Purpose: The recorded edit takes the order with the highest number.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    private static (MatchState State, string? Refusal) RemoveLast(MatchState state, SeatId seat)
    {
        HireResult result = HireOrders.Remove(state, seat, state.Seats.First(candidate => candidate.Id == seat).HireOrders.Max(order => order.Number));
        return (result.State, result.Refusal);
    }

    /// <summary>Dismisses a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the recorded unit.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="edit">The edit.</param>
    private static (MatchState State, string? Refusal) Dismiss(GameMap map, MatchState state, SeatId seat, JsonElement edit)
    {
        DismissResult result = Dismissal.Dismiss(map, state, seat, Unit(edit));
        return (result.State, result.Refusal);
    }

    /// <summary>Finds a queue item by its name in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the recorded names such as credits and fortification.</para>
    /// <para>When to use: By <see cref="Queue"/>.</para>
    /// <para>Expected outcome: The item.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    private static QueueItem Item(string? name) =>
        Enum.GetValues<QueueItem>().FirstOrDefault(item => string.Equals(BuildRules.ItemName(item), name, StringComparison.Ordinal), (QueueItem)(-1)) is var found && Enum.IsDefined(found) ? found : throw new InvalidDataException("Bad item " + name);
}
