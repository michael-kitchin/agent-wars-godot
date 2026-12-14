using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Gives and cancels the standing orders that a reply's rows ask for.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>executeStandingOrders</c> for <c>assign_order</c> and <c>cancel_order</c> rows: the checks of the order object that come before the shared assignment rules, in the reference's order, and the texts a model is told.</para>
/// <para>When to use: By <see cref="OrderRowApplication"/>, once for each such row, in the order the model wrote them.</para>
/// <para>Expected outcome: The workspace holds the order, or the reason it was refused comes back.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StandingOrderRows
{
    /// <summary>The reason given for an <c>assign_order</c> row with no usable order type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fixed text, which lists the five types the model may write.</para>
    /// <para>When to use: When the row has no <c>order.type</c> or an unknown one.</para>
    /// <para>Expected outcome: The same text for every such row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NeedsType = "assign_order requires order.type: defend | march | pursue | patrol | hold_fire";

    /// <summary>Gives one unit a standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the unit, the order type and the parts the type needs, then hands the request to <see cref="StandingOrderAssignment"/>.</para>
    /// <para>When to use: For each <c>assign_order</c> row.</para>
    /// <para>Expected outcome: Null when the order was stored (or a march that arrived cleared the old one), else the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="row">The row.</param>
    public static string? Assign(ConsultWorkspace workspace, OrderEntry.AssignOrder row)
    {
        MatchUnit? unit = RowUnits.Find(workspace.State, row.Unit);
        if (unit is null || unit.Owner != Owner.Of(workspace.Seat))
        {
            return $"Unit not found: {row.Unit}";
        }

        if (TypeOf(row.Order) is not { } type)
        {
            return NeedsType;
        }

        StandingOrderRequest request = Request(workspace, unit.Id, type, row);
        if (type == StandingOrderType.Pursue && request.TargetUnit is null)
        {
            return PursueRefusal(workspace, request, row);
        }

        if (type == StandingOrderType.Defend && row.Order?["defendHex"] is { } post && CellOf(row, post) is null)
        {
            return Apply(workspace, request with { Target = null }, probeOnly: true) ?? StandingOrderMessages.DefendOffMap;
        }

        return Apply(workspace, request, probeOnly: false);
    }

    /// <summary>Cancels the standing order of one unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference ignores the answer of a cancel, so a unit with no order, or a missile, costs the row nothing.</para>
    /// <para>When to use: For each <c>cancel_order</c> row.</para>
    /// <para>Expected outcome: The order is gone when there was one to cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unitText">The unit ID as written.</param>
    public static void Cancel(ConsultWorkspace workspace, string unitText)
    {
        if (RowUnits.Find(workspace.State, unitText) is not { } unit)
        {
            return;
        }

        workspace.TryApply(state => StandingOrderAssignment.Cancel(state, Owner.Of(workspace.Seat), unit.Id) is { State: { } changed } ? changed : state);
    }

    /// <summary>Hands a standing order request to the shared assignment rules and keeps the result.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the same rules that a human's order goes through, against the workspace's plan state, and stores the new orders only when asked to. A probe shows which refusal would come without changing anything.</para>
    /// <para>When to use: For each request, and for probes that find the reason to give for a row the checks of this class pass.</para>
    /// <para>Expected outcome: Null when the request was accepted, else the refusal text. The workspace's standing orders change only when the request was accepted and <paramref name="probeOnly"/> is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="request">The request to assign.</param>
    /// <param name="probeOnly">True to leave the workspace unchanged.</param>
    private static string? Apply(ConsultWorkspace workspace, StandingOrderRequest request, bool probeOnly)
    {
        string? refusal = null;
        workspace.TryApply(state =>
        {
            StateChange change = StandingOrderAssignment.Assign(workspace.Map, PlanState.Over(state, workspace), Owner.Of(workspace.Seat), request);
            refusal = change.Refusal;
            return probeOnly || change.State is null ? state : state with { StandingOrders = change.State.StandingOrders };
        });
        return refusal;
    }

    /// <summary>Finds the reason to give for a pursue order whose target was not found.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of the reference's checks. An earlier refusal, such as one about the unit, comes first. Only when the shared rules would say the order needs a target does this say whether none was named or the named one was not found.</para>
    /// <para>When to use: By <see cref="Assign"/> for a pursue order without a target unit.</para>
    /// <para>Expected outcome: The refusal text. The workspace is not changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="request">The request that has no target unit.</param>
    /// <param name="row">The row, which holds the target ID as written.</param>
    private static string? PursueRefusal(ConsultWorkspace workspace, StandingOrderRequest request, OrderEntry.AssignOrder row)
    {
        string? earlier = Apply(workspace, request, probeOnly: true);
        string? target = JsValues.Text(row.Order?["targetUnitId"]);
        if (earlier != StandingOrderMessages.PursueNeedsTarget)
        {
            return earlier;
        }

        return string.IsNullOrEmpty(target) ? StandingOrderMessages.PursueNeedsTarget : $"Target unit not found: {target}";
    }

    /// <summary>Reads the type of a standing order from the order object.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the model to the five types of the reference, matched exactly as written.</para>
    /// <para>When to use: By <see cref="Assign"/>, before anything else of the order is read.</para>
    /// <para>Expected outcome: The type, or null when the order is missing or its type is absent or unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The <c>order</c> object of the row, or null.</param>
    private static StandingOrderType? TypeOf(JsonObject? order) => JsValues.Text(order?["type"]) switch
    {
        "defend" => StandingOrderType.Defend,
        "march" => StandingOrderType.March,
        "pursue" => StandingOrderType.Pursue,
        "patrol" => StandingOrderType.Patrol,
        "hold_fire" => StandingOrderType.HoldFire,
        _ => null,
    };

    /// <summary>Builds the assignment request from the fields of a row's order object.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the model's loose JSON into the typed request of the shared rules, as the reference does: the target hex comes from the defend hex or the destination, avoid and engage flags are read the way JavaScript reads them, a distance must be a whole number, and a pursue target counts only when it is a unit of another seat that the seat can see.</para>
    /// <para>When to use: By <see cref="Assign"/>, once the type is known.</para>
    /// <para>Expected outcome: The request. A field that is absent or unusable is left unset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unit">The unit that gets the order.</param>
    /// <param name="type">The type of the order.</param>
    /// <param name="row">The row, which holds the order object and the resolved cells.</param>
    private static StandingOrderRequest Request(ConsultWorkspace workspace, UnitId unit, StandingOrderType type, OrderEntry.AssignOrder row)
    {
        JsonObject order = row.Order!;
        var request = new StandingOrderRequest(unit, type)
        {
            Target = CellOf(row, order[type == StandingOrderType.Defend ? "defendHex" : "destination"]),
            AvoidsEnemies = order["avoidEnemies"] is { } avoid ? JsValues.Truthy(avoid) : null,
            EngagesEnRoute = order["engageEnRoute"] is JsonValue flag && flag.GetValueKind() == JsonValueKind.True,
            MaxDistance = JsValues.Number(order["maxDistance"]) is { } distance && Math.Floor(distance) == distance && Math.Abs(distance) < int.MaxValue ? (int)distance : null,
        };
        if (type == StandingOrderType.Pursue && RowUnits.Find(workspace.View.State, JsValues.Text(order["targetUnitId"]) ?? string.Empty) is { } target && target.Owner != Owner.Of(workspace.Seat))
        {
            request = request with { TargetUnit = target.Id };
        }

        return type == StandingOrderType.Patrol ? WithWaypoints(request, row) : request;
    }

    /// <summary>Adds the waypoints of a patrol order to its request.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the waypoints up to the first one that is not on the map, and records where that was, so the shared rules can refuse the order with the same reason as the reference.</para>
    /// <para>When to use: By <c>Request</c>, for patrol orders.</para>
    /// <para>Expected outcome: The request with the resolved waypoints, the number of waypoints written, and the position of the first one that could not be placed. A missing list gives a count of zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request so far.</param>
    /// <param name="row">The row, which holds the order object and the resolved cells.</param>
    private static StandingOrderRequest WithWaypoints(StandingOrderRequest request, OrderEntry.AssignOrder row)
    {
        if (row.Order?["waypoints"] is not JsonArray written)
        {
            return request with { WaypointCount = 0 };
        }

        ImmutableArray<HexCell>.Builder cells = ImmutableArray.CreateBuilder<HexCell>();
        int? unplaced = null;
        for (int index = 0; index < written.Count; index++)
        {
            if (unplaced is null && CellOf(row, written[index]) is { } cell)
            {
                cells.Add(cell);
            }
            else
            {
                unplaced ??= index;
            }
        }

        return request with { Waypoints = cells.ToImmutable(), WaypointCount = written.Count, UnplacedWaypoint = unplaced };
    }

    /// <summary>Looks up the cell of a hex code that the row names.</summary>
    /// <remarks>
    /// <para>Purpose: The row reader already resolved every code of the order object, so later steps look the cell up instead of resolving the code again.</para>
    /// <para>When to use: For the defend hex, the destination and each waypoint.</para>
    /// <para>Expected outcome: The cell, or null when the field is not text or its code was not on this map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row, which holds the resolved cells by code.</param>
    /// <param name="node">The field as written.</param>
    private static HexCell? CellOf(OrderEntry.AssignOrder row, JsonNode? node) =>
        JsValues.Text(node) is { } code && row.Cells.TryGetValue(code, out HexCell cell) ? cell : null;
}
