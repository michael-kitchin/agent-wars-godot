using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Storage;

namespace AgentWars.Core.CommanderTools;

/// <summary>The standing order of a unit as the assessment shows it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>getStandingOrderForUnit</c>: the type, the status and the places the order names, without the cached route.</para>
/// <para>When to use: By the unit assessment.</para>
/// <para>Expected outcome: An object, or null for a unit with no order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StandingOrderFields
{
    /// <summary>Gives the order of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the live orders, so an order set during the consultation shows at once.</para>
    /// <para>When to use: When a unit is described.</para>
    /// <para>Expected outcome: The object with the keys in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unit">The unit.</param>
    public static JsonNode? For(ConsultWorkspace workspace, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(unit);
        GameLog.Trace("Reading the order of {0}", unit.Id);
        StandingOrder? order = workspace.State.StandingOrders.Values.FirstOrDefault(candidate => candidate.Unit == unit.Id && candidate.Owner == unit.Owner);
        if (order is null)
        {
            return null;
        }

        var codes = workspace.View.Codes;
        var fields = new JsonObject { ["type"] = StoredText.Of(order.Type), ["status"] = StoredText.Of(order.Status) };
        if (order.Type == StandingOrderType.March && order.Target is { } destination)
        {
            fields["destination"] = codes.Code(destination);
        }

        if (order.Type == StandingOrderType.Defend && order.Target is { } post)
        {
            fields["defendHex"] = codes.Code(post);
        }

        if (order.NextMove is { } next)
        {
            fields["nextMoveHex"] = codes.Code(next);
        }

        if (order.Type == StandingOrderType.Patrol)
        {
            fields["waypoints"] = new JsonArray([.. order.Waypoints.Select(cell => (JsonNode)codes.Code(cell))]);
        }

        if (order.Type == StandingOrderType.Pursue && order.TargetUnit is { } target)
        {
            fields["targetUnitId"] = StoredText.Of(target);
        }

        return fields;
    }
}
