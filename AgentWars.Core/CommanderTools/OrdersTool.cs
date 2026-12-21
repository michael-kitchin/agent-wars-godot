using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The query_orders tool.</summary>
/// <remarks>
/// <para>Purpose: Lets a commander read the standing orders of its units, with their cached routes.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: An answer object, which is an error object for a bad call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrdersTool
{
    /// <summary>Answers a call of query_orders.</summary>
    /// <remarks>
    /// <para>Purpose: Reads one unit's order, or all of the seat's orders in the order of their unit IDs.</para>
    /// <para>When to use: Called for each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call</param>
    /// <param name="workspace">The consultation's workspace</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a query_orders call");
        bool hasUnit = ToolArguments.Has(arguments, "unitId");
        if (!hasUnit && !ToolArguments.IsTrue(arguments, "all"))
        {
            return ToolArguments.Error("query_orders requires unitId or all (true)");
        }

        MapCodes codes = workspace.View.Codes;
        IEnumerable<StandingOrder> own = workspace.State.StandingOrders.Values
            .Where(order => order.Owner == Owner.Of(workspace.Seat))
            .OrderBy(order => StoredText.Of(order.Unit), StringComparer.Ordinal);
        if (hasUnit)
        {
            string name = ToolArguments.Find(arguments, "unitId")?.ToString() ?? "null";
            StandingOrder? found = own.FirstOrDefault(order => string.Equals(StoredText.Of(order.Unit), name, StringComparison.Ordinal));
            return found is null
                ? ToolArguments.Error($"No standing order found for unit {name}")
                : new JsonObject { ["status"] = "ok", ["error"] = null, ["orders"] = new JsonArray(Row(found, codes, workspace.Map, workspace.State.TurnNumber)) };
        }

        return new JsonObject { ["status"] = "ok", ["error"] = null, ["orders"] = new JsonArray([.. own.Select(order => (JsonNode)Row(order, codes, workspace.Map, workspace.State.TurnNumber))]) };
    }

    /// <summary>Tells whether the reference stores no route at all for an order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows null when the order's route column is empty, and the dummy center when the column holds a route with no next move. A hold fire order, an air order made this turn, and a defend order that is on its way but has no cached segments have no route column: only the refresh of a unit on the ground writes one, and the refresh walks a defender back with segments, or leaves a unit aboard a carrier alone.</para>
    /// <para>When to use: By <c>Row</c> when the order has no next move.</para>
    /// <para>Expected outcome: True when the reference answers null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="turn">The current turn.</param>
    private static bool HasNoStoredRoute(StandingOrder order, int turn) =>
        order.Type == StandingOrderType.HoldFire
        || (order.Unit.Type == UnitType.Air && order.CreatedTurn >= turn)
        || (order.Type == StandingOrderType.Defend && order.Status == StandingOrderStatus.EnRoute && order.RouteSegments.IsDefaultOrEmpty);

    /// <summary>Writes one order as the tool shows it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's fields in its order, with each hex as its briefing code. An order that has a stored route but no next move shows the hex nearest to latitude 0 and longitude 0, as the reference does. A hold fire order, and the order of an air unit made this turn, have no stored route and show null, because only the refresh of a unit on the ground writes one.</para>
    /// <para>When to use: Called by <c>Run</c>.</para>
    /// <para>Expected outcome: The order's object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The standing order</param>
    /// <param name="codes">The codes of the map</param>
    /// <param name="map">The loaded map</param>
    /// <param name="turn">The current turn</param>
    private static JsonObject Row(StandingOrder order, MapCodes codes, GameMap map, int turn)
    {
        var row = new JsonObject
        {
            ["unitId"] = StoredText.Of(order.Unit),
            ["type"] = StoredText.Of(order.Type),
            ["status"] = StoredText.Of(order.Status),
            ["turnsRemaining"] = order.TurnsRemaining,
            ["nextMoveHex"] = order.NextMove is { } next ? codes.Code(next) : HasNoStoredRoute(order, turn) ? null : codes.Code(ToolHexCodes.NearestToOrigin(map)),
        };
        System.Collections.Immutable.ImmutableArray<System.Collections.Immutable.ImmutableArray<HexCell>> segments = order.RouteSegments;
        if (!segments.IsDefaultOrEmpty)
        {
            row["cachedOriginH3"] = StoredText.Of(segments[0][0]);
            int number = 0;
            row["cachedRouteSegments"] = new JsonArray([.. segments.Select(cells => (JsonNode)new JsonObject { ["turn"] = ++number, ["hexes"] = Codes(cells, codes) })]);
        }

        switch (order.Type)
        {
            case StandingOrderType.March when order.Target is { } destination:
                row["destination"] = codes.Code(destination);
                break;
            case StandingOrderType.Defend when order.Target is { } post:
                row["defendHex"] = codes.Code(post);
                break;
            case StandingOrderType.Pursue when order.TargetUnit is { } target:
                row["targetUnitId"] = StoredText.Of(target);
                break;
            case StandingOrderType.Patrol:
                row["waypoints"] = Codes(order.Waypoints, codes);
                break;
            default:
                break;
        }

        return row;
    }

    /// <summary>Writes a list of hexes as a list of codes.</summary>
    /// <remarks>
    /// <para>Purpose: Every position in an answer is a briefing code.</para>
    /// <para>When to use: Called by <c>Row</c>.</para>
    /// <para>Expected outcome: A JSON array of codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes</param>
    /// <param name="codes">The codes of the map</param>
    private static JsonArray Codes(IEnumerable<HexCell> cells, MapCodes codes) => new([.. cells.Select(cell => (JsonNode)JsonValue.Create(codes.Code(cell)))]);
}
