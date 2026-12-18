using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>The rows of the Orders tab for the drafts of a battle.</summary>
/// <remarks>
/// <para>Purpose: Gives the same row groups as the world map's tab, with the battle's own hex codes and the header of the queue.</para>
/// <para>When to use: When the drafts of a battle change.</para>
/// <para>Expected outcome: Four groups of rows: movement, ranged attacks, air strikes and drops, and no missile launches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOrderRows
{
    /// <summary>Gives the header of the queue.</summary>
    /// <param name="count">The number of queued orders.</param>
    /// <param name="beat">The beat the orders are for.</param>
    public static string Header(int count, int beat) => string.Create(CultureInfo.InvariantCulture, $"{count} queued for beat {beat}");

    /// <summary>Gives the groups of rows.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="drafts">The drafts.</param>
    public static ImmutableArray<ImmutableArray<OrderRow>> Of(BattlePlanning planning, BattleDrafts drafts)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(drafts);
        OrderRow Row(OrderGroup group, SubUnitId unit, HexCell target, string? note)
        {
            SubUnit? own = planning.Find(unit);
            UnitId stand = TacticalLossIds.Encode(unit);
            string detail = OrderRows.Detail(planning.Context.Area.TryCode(target), own is null ? null : HexRange.Distance(own.Cell, target), note);
            return new OrderRow(group, stand, BattleNames.Of(stand), null, detail, true);
        }

        return
        [
            [
                .. drafts.Moves.Select(order => Row(OrderGroup.Movement, order.Unit, order.To, null)),
                .. drafts.Ferries.Select(order => Row(OrderGroup.Movement, order.Unit, order.Destination, "Ferry")),
            ],
            [.. drafts.Ranged.Select(order => Row(OrderGroup.RangedAttacks, order.Unit, order.Target, null))],
            [
                .. drafts.Strikes.Select(order => Row(OrderGroup.AirStrikes, order.Unit, order.Target, OrderRows.LabelOf(order.TargetType))),
                .. drafts.Drops.Select(order => Row(OrderGroup.AirStrikes, order.Unit, order.Target, "Air drop")),
            ],
            [],
        ];
    }
}
