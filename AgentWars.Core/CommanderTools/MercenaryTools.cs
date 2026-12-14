using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Consultations;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The query_mercenaries and hire_mercenaries tools.</summary>
/// <remarks>
/// <para>Purpose: Let a commander see what it may hire and place or cancel hire orders.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: Answer objects, which are error objects for a bad call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MercenaryTools
{
    /// <summary>Answers a call of query_mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the seat's funds and orders, or what one hex offers.</para>
    /// <para>When to use: Called for each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call</param>
    /// <param name="workspace">The consultation's workspace</param>
    public static JsonObject QueryMercenaries(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a query_mercenaries call");
        MatchState state = workspace.State;
        if (ToolArguments.Has(arguments, "hex"))
        {
            return QueryHex(arguments, workspace, state);
        }

        MatchSeat own = Own(state, workspace.Seat);
        (int upkeep, int count) = HireFees.Upkeep(workspace.Map, state, workspace.Seat);
        var answer = new JsonObject
        {
            ["status"] = "ok",
            ["credits"] = own.Credits,
            ["upkeepPerTurn"] = upkeep,
            ["pendingHireFees"] = own.HireOrders.Sum(order => order.ReservedCredits),
            ["mercenaryCount"] = count,
        };
        answer["orders"] = new JsonArray([.. own.HireOrders.Select(order => (JsonNode)new JsonObject
        {
            ["orderId"] = order.Number,
            ["kind"] = StoredText.Of(order.Kind),
            ["position"] = workspace.View.Codes.Code(order.Cell),
            ["unitType"] = StoredText.Of(order.Type),
            ["count"] = order.Count,
            ["unitId"] = order.NeutralUnit is { } unit ? StoredText.Of(unit) : null,
            ["fee"] = HireFees.OfOrder(workspace.Map, state, order),
        })]);
        return answer;
    }

    /// <summary>Answers a call of hire_mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: Raises units, rehires a Neutral unit, or cancels an order, after the checks the reference makes in its order.</para>
    /// <para>When to use: Called for each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer with the new funds, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call</param>
    /// <param name="workspace">The consultation's workspace</param>
    public static JsonObject HireMercenaries(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a hire_mercenaries call");
        return ToolArguments.Text(arguments, "action") switch
        {
            "cancel" => Cancel(arguments, workspace),
            "rehire" => Rehire(arguments, workspace),
            "raise" => Raise(arguments, workspace),
            _ => ToolArguments.Error("hire_mercenaries requires action raise, rehire, or cancel."),
        };
    }

    /// <summary>Answers a query for one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the hex offers: funds, what can be raised, who can be rehired and what is already ordered.</para>
    /// <para>When to use: Called by <c>QueryMercenaries</c>.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="workspace">The workspace</param>
    /// <param name="state">The state to read</param>
    private static JsonObject QueryHex(JsonNode? arguments, ConsultWorkspace workspace, MatchState state)
    {
        HexCell? cell = ToolHexCodes.Read(arguments, workspace.View.Codes, out string? problem);
        if (cell is not { } hex)
        {
            return ToolArguments.Error(problem ?? ToolHexCodes.NotACode);
        }

        GameMap map = workspace.Map;
        SeatId seat = workspace.Seat;
        MatchSeat own = Own(state, seat);
        HexHire? hire = HireRules.Evaluate(map, state, seat, hex, SeatPerspective.For(map, state, seat));
        if (hire is null)
        {
            return ToolArguments.Error(HireMessages.NothingHere);
        }

        IReadOnlyDictionary<UnitId, string> names = UnitDisplayNames.Lookup(state.Units);
        ImmutableArray<HireOrder> here = [.. own.HireOrders.Where(order => order.Cell == hex)];
        int used = here.Where(order => order.Kind == HireKind.Raise).Sum(order => BuildRules.UnitCost(map.Profile.Rules, order.Type) * order.Count);
        int capacityLeft = hire.Capacity - used;
        string? raiseBlocked = hire.RaiseBlocked;
        string? shortage = null;
        JsonObject? raise = null;
        if (raiseBlocked is null)
        {
            shortage = OneUnitShortage(hire.RaiseOptions, capacityLeft, own.Credits);
            if (shortage is null)
            {
                ImmutableArray<RaiseOption> options = [.. hire.RaiseOptions.Where(option => HireOrders.Shortage(own.Credits, option.Fee, option.UnitCost, capacityLeft) is null)];
                if (options.Length > 0)
                {
                    raise = new JsonObject
                    {
                        ["capacityPerTurn"] = hire.Capacity,
                        ["capacityLeft"] = capacityLeft,
                        ["options"] = new JsonArray([.. options.Select(option => (JsonNode)new JsonObject { ["unitType"] = StoredText.Of(option.Type), ["unitCost"] = option.UnitCost, ["fee"] = option.Fee, ["upkeep"] = option.Upkeep })]),
                    };
                }
            }
        }

        HashSet<UnitId> ordered = [.. here.Where(order => order.Kind == HireKind.Rehire).Select(order => order.NeutralUnit).OfType<UnitId>()];
        JsonArray rehires = new([.. hire.Rehires.Where(candidate => !ordered.Contains(candidate.Unit)).Select(candidate => (JsonNode)new JsonObject
        {
            ["unitId"] = StoredText.Of(candidate.Unit),
            ["unitType"] = StoredText.Of(candidate.Type),
            ["displayName"] = names.GetValueOrDefault(candidate.Unit, UnitLabels.Of(candidate.Unit)),
            ["fee"] = candidate.Fee,
            ["upkeep"] = candidate.Upkeep,
        })]);
        JsonArray pending = new([.. here.Select(order => (JsonNode)new JsonObject
        {
            ["orderId"] = order.Number,
            ["kind"] = StoredText.Of(order.Kind),
            ["unitType"] = StoredText.Of(order.Type),
            ["count"] = order.Count,
            ["unitId"] = order.NeutralUnit is { } unit ? StoredText.Of(unit) : null,
            ["displayName"] = order.Kind == HireKind.Rehire && order.NeutralUnit is { } neutral ? names.GetValueOrDefault(neutral, UnitLabels.Of(neutral)) : null,
            ["fee"] = HireFees.OfOrder(map, state, order),
        })]);
        bool available = (hire.Blocked is null && (raise is not null || shortage is not null || rehires.Count > 0)) || pending.Count > 0;
        (int upkeep, int count) = HireFees.Upkeep(map, state, seat);
        return new JsonObject
        {
            ["status"] = "ok",
            ["funds"] = new JsonObject { ["credits"] = own.Credits, ["upkeepPerTurn"] = upkeep, ["pendingHireFees"] = own.HireOrders.Sum(order => order.ReservedCredits), ["mercenaryCount"] = count },
            ["hireAvailable"] = available,
            ["unavailableReason"] = available ? null : hire.Blocked ?? raiseBlocked ?? HireMessages.NothingHere,
            ["raise"] = raise,
            ["raiseBlockedReason"] = raise is not null ? null : raiseBlocked,
            ["raiseShortage"] = shortage,
            ["rehireUnits"] = rehires,
            ["pendingOrders"] = pending,
            ["position"] = workspace.View.Codes.Code(hex),
        };
    }

    /// <summary>Tells why no unit can be raised although the hex could raise one.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tells a commander whether credits or capacity ran out.</para>
    /// <para>When to use: Called by <c>QueryHex</c>.</para>
    /// <para>Expected outcome: The note, or null when some option fits or there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The raise options</param>
    /// <param name="capacityLeft">The capacity not yet ordered</param>
    /// <param name="balance">The seat's credits</param>
    private static string? OneUnitShortage(ImmutableArray<RaiseOption> options, int capacityLeft, int balance)
    {
        if (options.IsEmpty || options.Any(option => HireOrders.Shortage(balance, option.Fee, option.UnitCost, capacityLeft) is null))
        {
            return null;
        }

        bool capacityFits = options.Any(option => option.UnitCost <= capacityLeft);
        bool creditsFit = options.Any(option => !(option.Fee > 0 && option.Fee > balance));
        return capacityFits && !creditsFit ? HireMessages.AllocatedCredits : !capacityFits && creditsFit ? HireMessages.AllocatedCapacity : HireMessages.AllocatedBoth;
    }

    /// <summary>Places a raise order.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the hex, the type and the count in the reference's order, then places the order.</para>
    /// <para>When to use: Called by <c>HireMercenaries</c>.</para>
    /// <para>Expected outcome: The new funds with the order's number, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="workspace">The workspace</param>
    private static JsonObject Raise(JsonNode? arguments, ConsultWorkspace workspace)
    {
        HexCell? cell = ToolHexCodes.Read(arguments, workspace.View.Codes, out string? problem);
        if (cell is not { } hex)
        {
            return ToolArguments.Error(problem ?? ToolHexCodes.NotACode);
        }

        UnitType? type = Enum.GetValues<UnitType>().Cast<UnitType?>().FirstOrDefault(candidate => candidate is { } found && MercenaryPrices.IsHireable(found) && string.Equals(StoredText.Of(found), ToolArguments.Text(arguments, "unitType"), StringComparison.Ordinal));
        if (type is not { } wanted)
        {
            return ToolArguments.Error(HireMessages.WrongType);
        }

        int? count = ToolArguments.Whole(arguments, "count");
        if (count is not { } many || many < MercenaryPrices.MinCount || many > MercenaryPrices.MaxCount)
        {
            return ToolArguments.Error(HireMessages.Count);
        }

        return Place(workspace, new HireRequest(HireKind.Raise, hex, wanted, many, null));
    }

    /// <summary>Places a rehire order.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the Neutral unit's ID as text, trimmed.</para>
    /// <para>When to use: Called by <c>HireMercenaries</c>.</para>
    /// <para>Expected outcome: The new funds with the order's number, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="workspace">The workspace</param>
    private static JsonObject Rehire(JsonNode? arguments, ConsultWorkspace workspace)
    {
        string? text = ToolArguments.Text(arguments, "unitId")?.Trim();
        if (string.IsNullOrEmpty(text) || UnitId.TryParse(text) is not { } unit)
        {
            return ToolArguments.Error(HireMessages.NotEligible);
        }

        return Place(workspace, new HireRequest(HireKind.Rehire, workspace.Map.Hexes.Keys.First(), unit.Type, 1, unit));
    }

    /// <summary>Cancels a hire order.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the order's credits back.</para>
    /// <para>When to use: Called by <c>HireMercenaries</c>.</para>
    /// <para>Expected outcome: The new funds, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="workspace">The workspace</param>
    private static JsonObject Cancel(JsonNode? arguments, ConsultWorkspace workspace)
    {
        int? number = ToolArguments.Whole(arguments, "orderId");
        if (number is not { } order || order < 1)
        {
            return ToolArguments.Error(HireMessages.OrderMissing);
        }

        string? refusal = null;
        bool applied = workspace.TryApply(state =>
        {
            HireResult result = HireOrders.Remove(state, workspace.Seat, order);
            refusal = result.Refusal;
            return result.State;
        });
        return !applied ? ToolArguments.Error(ToolArguments.ConsultationEnded) : refusal is not null ? ToolArguments.Error(refusal) : Funds(workspace, null);
    }

    /// <summary>Places an order through the port's hire rules.</summary>
    /// <remarks>
    /// <para>Purpose: One path places every order, whoever asks.</para>
    /// <para>When to use: Called by <c>Raise</c> and <c>Rehire</c>.</para>
    /// <para>Expected outcome: The new funds with the order's number, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace</param>
    /// <param name="request">The request</param>
    private static JsonObject Place(ConsultWorkspace workspace, HireRequest request)
    {
        string? refusal = null;
        int? number = null;
        bool applied = workspace.TryApply(state =>
        {
            HireResult result = HireOrders.Place(workspace.Map, state, workspace.Seat, request);
            refusal = result.Refusal;
            number = result.Number;
            return result.State;
        });
        return !applied ? ToolArguments.Error(ToolArguments.ConsultationEnded) : refusal is not null ? ToolArguments.Error(refusal) : Funds(workspace, number);
    }

    /// <summary>Writes the funds after a hire change.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what is left to spend and what is reserved.</para>
    /// <para>When to use: Called after an order is placed or cancelled.</para>
    /// <para>Expected outcome: An ok answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace</param>
    /// <param name="number">The new order's number, or null</param>
    private static JsonObject Funds(ConsultWorkspace workspace, int? number)
    {
        MatchSeat own = Own(workspace.State, workspace.Seat);
        var answer = new JsonObject { ["status"] = "ok" };
        if (number is { } placed)
        {
            answer["orderId"] = placed;
        }

        answer["credits"] = own.Credits;
        answer["pendingHireFees"] = own.HireOrders.Sum(order => order.ReservedCredits);
        return answer;
    }

    /// <summary>Finds the seat's own record.</summary>
    /// <remarks>
    /// <para>Purpose: Every tool reads the seat's credits and orders.</para>
    /// <para>When to use: Called by the tools above.</para>
    /// <para>Expected outcome: The seat.</para>
    /// <para>Exceptions: An invalid operation exception when the seat is not in the match.</para>
    /// </remarks>
    /// <param name="state">The match state</param>
    /// <param name="seat">The seat</param>
    private static MatchSeat Own(MatchState state, SeatId seat) => state.Seats.FirstOrDefault(candidate => candidate.Id == seat) ?? throw new InvalidOperationException("The seat is not in the match.");
}
