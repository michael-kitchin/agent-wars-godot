using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Replays the operations tick of a recorded turn.</summary>
/// <remarks>
/// <para>Purpose: Gives a state after a recorded turn the operations and standing orders that the recording held before it, steps the stored operations, and takes the first step of each operation that the recording shows as launched in that tick. The engine's own choice of what to launch cannot be repeated, because the campaigns, postures and agreements of the recorded matches are not in the extract.</para>
/// <para>When to use: By the recorded turn tests.</para>
/// <para>Expected outcome: The state with the cargo and the operation memory that the tick leaves, and the operations that it keeps.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
/// </remarks>
internal static class RecordedOperationTick
{
    /// <summary>Replays the tick.</summary>
    /// <remarks>
    /// <para>Purpose: Steps what the recording held, in the order of the seats.</para>
    /// <para>When to use: Once for each recorded turn.</para>
    /// <para>Expected outcome: The state after the tick and what each seat kept, written as text.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="known">The state after the turn.</param>
    /// <param name="names">The seat names of the recording, in the order of the seats.</param>
    /// <param name="row">The recorded operations of the turn.</param>
    public static (MatchState State, string[] Kept) Replay(GameMap map, MatchState known, string[] names, JsonElement row)
    {
        Dictionary<string, ImmutableArray<Operation>> before = Stored(row.GetProperty("before"));
        Dictionary<string, ImmutableArray<Operation>> after = Stored(row.GetProperty("after"));
        MatchState state = WithOrders(known, row.GetProperty("ordersBefore"));
        state = state with
        {
            Seats = [.. state.Seats.Select((seat, index) => seat with { Memory = seat.Memory with { Operations = before.GetValueOrDefault(names[index], []) } })],
        };
        List<string> kept = [];
        for (int index = 0; index < state.Seats.Length; index++)
        {
            SeatId seat = state.Seats[index].Id;
            ImmutableArray<Operation> stored = before.GetValueOrDefault(names[index], []);
            Operation[] launched = [.. after.GetValueOrDefault(names[index], []).Where(operation => stored.All(old => old.Id != operation.Id)).OrderBy(operation => operation.Id, StringComparer.Ordinal)];
            if (stored.IsEmpty && launched.Length == 0)
            {
                continue;
            }

            CommanderView view = CommanderView.ForEngine(map, state, seat);
            SeatTick tick = OperationTurnFlow.StepStored(view, state, seat);
            MatchState live = tick.State;
            foreach (Operation operation in launched)
            {
                Operation fresh = operation with { Phase = OperationPhase.Muster, PhaseTurn = operation.LaunchedTurn, Landing = operation.Method == OperationMethod.Air ? operation.Landing : null, SailWatch = null, LandingRepicked = false };
                live = OperationTurnFlow.StepLaunched(map, view, live, seat, fresh, tick.Kept);
            }

            state = live;
            kept.AddRange(tick.Kept.OrderBy(operation => operation.Id, StringComparer.Ordinal).Select(Describe));
        }

        return (state, [.. kept]);
    }

    /// <summary>Describes the operations that the recording holds after the tick.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the same text as Describe for each operation.</para>
    /// <para>When to use: By the recorded turn tests.</para>
    /// <para>Expected outcome: One text for each operation, in the order of the seats and the ids.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="row">The recorded operations of the turn.</param>
    /// <param name="names">The seat names of the recording.</param>
    public static string[] Recorded(JsonElement row, string[] names)
    {
        Dictionary<string, ImmutableArray<Operation>> after = Stored(row.GetProperty("after"));
        return [.. names.SelectMany(name => after.GetValueOrDefault(name, []).OrderBy(operation => operation.Id, StringComparer.Ordinal)).Select(Describe)];
    }

    /// <summary>Writes what a comparison needs of an operation.</summary>
    /// <remarks>
    /// <para>Purpose: The id, the phase, the landing hex, the units and the ships.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: One text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    public static string Describe(Operation operation) =>
        $"{operation.Id}|{operation.Phase}|{operation.Landing?.ToString() ?? "-"}|{string.Join(",", operation.Units)}|{string.Join(",", operation.Carriers)}";

    /// <summary>Reads the recorded operations of every seat.</summary>
    /// <remarks>
    /// <para>Purpose: The recording keeps, for each seat, its name and its operations.</para>
    /// <para>When to use: By Replay and Recorded, once for the before rows and once for the after rows.</para>
    /// <para>Expected outcome: A dictionary from the seat name to its operations.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">An operation in the rows cannot be read.</exception>
    /// <param name="seats">The recorded rows, each a seat name and a list of operations.</param>
    private static Dictionary<string, ImmutableArray<Operation>> Stored(JsonElement seats)
    {
        Dictionary<string, ImmutableArray<Operation>> stored = [];
        foreach (JsonElement seat in seats.EnumerateArray())
        {
            stored[seat[0].GetString() ?? string.Empty] = [.. seat[1].EnumerateArray().Select(Read)];
        }

        return stored;
    }

    /// <summary>Reads one recorded operation.</summary>
    /// <remarks>
    /// <para>Purpose: The recording names some properties differently from the operation reader, so they are renamed and nulls are left out before it is read.</para>
    /// <para>When to use: By Stored for each operation.</para>
    /// <para>Expected outcome: The operation, with the landing kept even when it is null.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">The operation cannot be read.</exception>
    /// <param name="operation">The recorded operation.</param>
    private static Operation Read(JsonElement operation)
    {
        JsonObject renamed = [];
        foreach (JsonProperty property in operation.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Null && property.Name != "landing")
            {
                continue;
            }

            string name = property.Name switch { "objective" => "objectiveH3", "muster" => "musterH3", "landing" => "landingH3", "units" => "unitIds", "carriers" => "carrierIds", _ => property.Name };
            renamed[name] = JsonNode.Parse(property.Value.GetRawText());
        }

        using JsonDocument document = JsonDocument.Parse(renamed.ToJsonString());
        return CommanderJson.ReadOperation(document.RootElement) ?? throw new InvalidDataException("A recorded operation cannot be read.");
    }

    /// <summary>Puts the standing orders that the recording held before the turn into the state.</summary>
    /// <remarks>
    /// <para>Purpose: The tick steps operations that depend on the orders the units had.</para>
    /// <para>When to use: By Replay, first.</para>
    /// <para>Expected outcome: The state with a standing order for each recorded row whose unit exists, except a march whose unit is already at its target.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A row names a unit id that cannot be read.</exception>
    /// <param name="state">The state after the turn.</param>
    /// <param name="rows">The recorded orders, each a unit, a type, a target and a status.</param>
    private static MatchState WithOrders(MatchState state, JsonElement rows)
    {
        ImmutableSortedDictionary<UnitId, StandingOrder>.Builder orders = state.StandingOrders.ToBuilder();
        foreach (JsonElement row in rows.EnumerateArray())
        {
            UnitId id = UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit in a recorded order");
            MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == id);
            StandingOrderType type = StoredText.ParseOrderType(row[1].GetString() ?? string.Empty);
            HexCell? target = row[2].ValueKind == JsonValueKind.String ? HexCell.Parse(row[2].GetString() ?? string.Empty) : null;
            if (unit is null || (type == StandingOrderType.March && unit.Cell == target))
            {
                continue;
            }

            orders[id] = new StandingOrder
            {
                Unit = id,
                Owner = unit.Owner,
                Type = type,
                Status = StoredText.ParseOrderStatus(row[3].GetString() ?? string.Empty),
                Origin = unit.Cell,
                CreatedTurn = state.TurnNumber - 1,
                Target = type is StandingOrderType.March or StandingOrderType.Defend ? target : null,
                TargetUnit = null,
                MaxDistance = null,
                AvoidsEnemies = false,
                Waypoints = [],
                WaypointIndex = 0,
                TurnEnds = [],
                TurnsRemaining = 0,
                NextMove = null,
            };
        }

        return state with { StandingOrders = orders.ToImmutable() };
    }
}
