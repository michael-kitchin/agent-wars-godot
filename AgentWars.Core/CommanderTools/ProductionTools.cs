using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Combat;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The query_production and set_build_queue tools.</summary>
/// <remarks>
/// <para>Purpose: Let a commander read the build queues of its hexes and replace the queue of one hex.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: Answer objects, which are error objects for a bad call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProductionTools
{
    /// <summary>The item names a queue may hold, as the tool lists them in its message.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's list in its order.</para>
    /// <para>When to use: Read by <c>SetBuildQueue</c>.</para>
    /// <para>Expected outcome: The names joined with a bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string ItemNames = string.Join('|', Enum.GetValues<QueueItem>().Select(BuildRules.ItemName));

    /// <summary>Answers a call of query_production.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the queue of one hex, or of every hex the seat controls.</para>
    /// <para>When to use: Called for each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call</param>
    /// <param name="workspace">The consultation's workspace</param>
    public static JsonObject QueryProduction(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a query_production call");
        MatchState state = workspace.State;
        IReadOnlySet<QueueItem> maxed = MaxedTypes(state, workspace.Seat);
        if (ToolArguments.Has(arguments, "hex"))
        {
            HexCell? cell = ToolHexCodes.Read(arguments, workspace.View.Codes, out string? problem);
            return cell is { } hex
                ? new JsonObject { ["status"] = "ok", ["production"] = Summary(workspace, state, hex, maxed) }
                : ToolArguments.Error(problem ?? ToolHexCodes.NotACode);
        }

        JsonArray queues = new([.. workspace.Map.Hexes.Keys.Where(hex => state.Control.TryGetValue(hex, out Owner owner) && owner == Owner.Of(workspace.Seat)).Select(hex => (JsonNode)Summary(workspace, state, hex, maxed))]);
        return new JsonObject { ["status"] = "ok", ["production"] = new JsonObject { ["controlledHexQueues"] = queues } };
    }

    /// <summary>Answers a call of set_build_queue.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the queue of a hex with one entry, as the reference does, after the checks it makes in its order.</para>
    /// <para>When to use: Called for each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer with the new queue, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call</param>
    /// <param name="workspace">The consultation's workspace</param>
    public static JsonObject SetBuildQueue(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a set_build_queue call");
        HexCell? chosen = ToolHexCodes.Read(arguments, workspace.View.Codes, out string? problem);
        if (chosen is not { } hex)
        {
            return ToolArguments.Error(problem ?? ToolHexCodes.NotACode);
        }

        QueueItem? item = ItemOf(ToolArguments.Text(arguments, "unitType"));
        if (item is not { } wanted)
        {
            return ToolArguments.Error($"set_build_queue requires unitType ({ItemNames}).");
        }

        double count = ToolArguments.Number(arguments, "count");
        if (!ToolArguments.IsWholeIn(count, BuildRules.MinEntryCount, BuildRules.MaxEntryCount))
        {
            return ToolArguments.Error($"set_build_queue count must be an integer from {BuildRules.MinEntryCount} to {BuildRules.MaxEntryCount}.");
        }

        MatchState state = workspace.State;
        GameMap map = workspace.Map;
        bool controlled = state.Control.TryGetValue(hex, out Owner owner) && owner == Owner.Of(workspace.Seat);
        ImmutableArray<QueueItem> available = BuildRules.AvailableItems(map, state, hex);
        string? noBuildReason = available.IsEmpty ? BuildQueueMessages.NoProduction : null;
        if (!controlled)
        {
            return ToolArguments.Error(noBuildReason ?? "Hex is not controlled by requester.");
        }

        if (available.IsEmpty)
        {
            return ToolArguments.Error(noBuildReason ?? "Build section is not available for this hex.");
        }

        if (!available.Contains(wanted))
        {
            return ToolArguments.Error(wanted == QueueItem.Naval && BuildRules.NavalBlockedBySeaAccess(map, state, hex)
                ? BuildQueueMessages.NoSeaAccess
                : $"set_build_queue unitType {BuildRules.ItemName(wanted)} is not available for this hex; available: {string.Join(", ", available.Select(BuildRules.ItemName))}.");
        }

        HashSet<QueueItem> maxed = MaxedTypes(state, workspace.Seat);
        ImmutableArray<QueueItem> unitTypes = [.. available.Where(candidate => BuildRules.UnitTypeOf(candidate) is not null)];
        if (BuildRules.UnitTypeOf(wanted) is not null && maxed.Contains(wanted) && unitTypes.Any(candidate => !maxed.Contains(candidate)))
        {
            return ToolArguments.Error($"set_build_queue unitType {BuildRules.ItemName(wanted)} is at deployment cap; queue a still-available type instead.");
        }

        string? refusal = null;
        bool applied = workspace.TryApply(current =>
        {
            BuildQueueEditResult result = BuildQueueEdits.SetQueue(map, current, workspace.Seat, hex, [new QueueEntry(wanted, (int)count)]);
            refusal = result.Refusal;
            return result.State;
        });
        if (!applied)
        {
            return ToolArguments.Error(ToolArguments.ConsultationEnded);
        }

        return refusal is not null
            ? ToolArguments.Error(refusal)
            : new JsonObject { ["status"] = "ok", ["production"] = Summary(workspace, workspace.State, hex, maxed) };
    }

    /// <summary>Finds the queue item of a name.</summary>
    /// <remarks>
    /// <para>Purpose: The reference accepts exactly the names it lists.</para>
    /// <para>When to use: Called by <c>SetBuildQueue</c>.</para>
    /// <para>Expected outcome: The item, or null for any other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name the model wrote</param>
    private static QueueItem? ItemOf(string? name) => Enum.GetValues<QueueItem>().Cast<QueueItem?>().FirstOrDefault(item => item is { } found && string.Equals(BuildRules.ItemName(found), name, StringComparison.Ordinal));

    /// <summary>Lists the unit types that a seat has at their cap.</summary>
    /// <remarks>
    /// <para>Purpose: Mercenaries do not count toward a cap.</para>
    /// <para>When to use: Called by both tools.</para>
    /// <para>Expected outcome: The queue items of those types.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state</param>
    /// <param name="seat">The seat</param>
    private static HashSet<QueueItem> MaxedTypes(MatchState state, SeatId seat)
    {
        UnitCaps caps = UnitCaps.ForSize(state.Settings.Size);
        HashSet<QueueItem> maxed = [];
        foreach (QueueItem item in Enum.GetValues<QueueItem>())
        {
            if (BuildRules.UnitTypeOf(item) is { } type && state.Units.Count(unit => unit.Owner.Seat == seat && !unit.IsMercenary && unit.Type == type) >= caps.For(type))
            {
                maxed.Add(item);
            }
        }

        return maxed;
    }

    /// <summary>Writes the queue of one hex as the tool shows it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's fields in its order, and ends with the hex's code.</para>
    /// <para>When to use: Called by both tools.</para>
    /// <para>Expected outcome: The queue's object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace</param>
    /// <param name="state">The state to read</param>
    /// <param name="hex">The hex</param>
    /// <param name="maxed">The unit types at their cap</param>
    private static JsonObject Summary(ConsultWorkspace workspace, MatchState state, HexCell hex, IReadOnlySet<QueueItem> maxed)
    {
        GameMap map = workspace.Map;
        SeatId seat = workspace.Seat;
        Owner? controller = state.Control.TryGetValue(hex, out Owner found) ? found : null;
        bool controlled = controller == Owner.Of(seat);
        HexInfrastructure infra = state.Infrastructure.GetValueOrDefault(hex);
        ImmutableArray<QueueItem> available = BuildRules.AvailableItems(map, state, hex);
        HexProduction production = state.Production.GetValueOrDefault(hex) ?? new HexProduction([], 0, null);
        ImmutableArray<QueueEntry> queue = production.Queue.IsDefault ? [] : production.Queue;
        int fortified = Fortifications.FortifiedCount(state, hex);
        int fortifiable = Fortifications.FortifiableCells(map, state, hex).Length;
        ImmutableArray<QueueItem> unitItems = [.. available.Where(item => BuildRules.UnitTypeOf(item) is not null)];
        ImmutableArray<QueueItem> unmaxed = [.. unitItems.Where(item => !maxed.Contains(item))];
        IEnumerable<QueueItem> shown = [.. (unmaxed.IsEmpty ? unitItems : unmaxed), .. available.Where(item => BuildRules.UnitTypeOf(item) is null)];
        var view = new JsonObject
        {
            ["controllerPlayerId"] = controller is { } owner ? OwnerTexts.Of(state, owner) : null,
            ["controlledByRequester"] = controlled,
            ["urbanHexCount"] = infra.UrbanCells,
            ["airportCount"] = infra.Airports,
            ["seaportCount"] = infra.Seaports,
        };
        if (controlled)
        {
            view["fortifiedCount"] = fortified;
            view["fortifiableCount"] = fortifiable;
        }

        view["availableUnitTypes"] = new JsonArray([.. shown.Select(item => (JsonNode)JsonValue.Create(BuildRules.ItemName(item)))]);
        if (controlled)
        {
            bool buildable = BuildRules.IsBuildable(state, seat, hex);
            QueueItem? next = queue.IsEmpty ? production.KeepBuilding : queue[0].Item;
            bool border = map.Hexes[hex].Role == HexRole.NeutralBorder;
            ImmutableArray<QueuePauseReason> reasons = infra.UrbanCells > 0 ? QueuePauseText.Reasons(buildable, next, border ? 0 : fortifiable, maxed) : [];
            view["buildPaused"] = !buildable;
            if (!reasons.IsEmpty)
            {
                view["pausedReasons"] = new JsonArray([.. reasons.Select(reason => (JsonNode)JsonValue.Create(QueuePauseText.Of(reason)))]);
            }

            view["storedPoints"] = Math.Max(0, production.StoredPoints);
        }

        view["buildSectionVisible"] = !available.IsEmpty;
        view["noBuildReason"] = available.IsEmpty ? BuildQueueMessages.NoProduction : null;
        int index = 0;
        view["entries"] = new JsonArray([.. queue.Select(entry => (JsonNode)new JsonObject { ["entryId"] = index + 1, ["queueIndex"] = index++, ["unitType"] = BuildRules.ItemName(entry.Item), ["count"] = entry.Count })]);
        view["hexCode"] = workspace.View.Codes.Code(hex);
        return view;
    }
}
