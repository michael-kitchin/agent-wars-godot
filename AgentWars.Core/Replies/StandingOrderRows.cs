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

    private static StandingOrderType? TypeOf(JsonObject? order) => JsValues.Text(order?["type"]) switch
    {
        "defend" => StandingOrderType.Defend,
        "march" => StandingOrderType.March,
        "pursue" => StandingOrderType.Pursue,
        "patrol" => StandingOrderType.Patrol,
        "hold_fire" => StandingOrderType.HoldFire,
        _ => null,
    };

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

    private static HexCell? CellOf(OrderEntry.AssignOrder row, JsonNode? node) =>
        JsValues.Text(node) is { } code && row.Cells.TryGetValue(code, out HexCell cell) ? cell : null;
}
