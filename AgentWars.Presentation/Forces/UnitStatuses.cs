using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Forces;

/// <summary>Works out each own unit's status for the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: One table, applied in order, decides whether a unit is idle, moving, embarked, holding or acting, so the idle rule is tested in one place.</para>
/// <para>When to use: Each time a view arrives or the drafts change.</para>
/// <para>Expected outcome: Idle means not embarked, nothing drafted this turn, and no standing order or one holding on the unit's own hex that is not a Defend or Hold fire order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitStatuses
{
    /// <summary>The text of a unit with nothing to do.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for both ways a unit can be idle.</para>
    /// <para>When to use: When a status is idle.</para>
    /// <para>Expected outcome: The word Idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string IdleText = "Idle";

    /// <summary>Gives every own unit's status.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the view's units and standing orders and the turn's drafts.</para>
    /// <para>When to use: When the Forces model is made.</para>
    /// <para>Expected outcome: One status for each own unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, for hex codes.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="drafts">The orders drafted this turn.</param>
    public static ImmutableDictionary<UnitId, UnitStatus> Of(GameMap map, MatchView view, OrderDrafts drafts)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(drafts);
        FrozenDictionary<HexCell, string> codes = HexCodes.For(map);
        string Code(HexCell cell) => codes.GetValueOrDefault(cell) ?? "?";
        Dictionary<UnitId, StandingOrder> orders = [];
        foreach (StandingOrder order in view.Own.StandingOrders)
        {
            orders[order.Unit] = order;
        }

        ImmutableDictionary<UnitId, UnitStatus>.Builder statuses = ImmutableDictionary.CreateBuilder<UnitId, UnitStatus>();
        foreach (OwnUnit unit in view.Own.Units)
        {
            statuses[unit.Id] = StatusOf(unit, orders.GetValueOrDefault(unit.Id), drafts, Code);
        }

        return statuses.ToImmutable();
    }

    /// <summary>Applies the table to one unit.</summary>
    /// <remarks>
    /// <para>Purpose: The first rule that matches wins: embarked, then the drafts, then the standing order.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The unit's status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="order">The unit's standing order, or null.</param>
    /// <param name="drafts">The drafts.</param>
    /// <param name="code">Gives a hex's code.</param>
    private static UnitStatus StatusOf(OwnUnit unit, StandingOrder? order, OrderDrafts drafts, Func<HexCell, string> code)
    {
        UnitId id = unit.Id;
        if (unit.Carrier is { } carrier)
        {
            return new UnitStatus(UnitStatusKind.Embarked, "Embarked, " + UnitLabels.Of(carrier));
        }

        foreach (FerryOrder ferry in drafts.Ferries.Where(draft => draft.Unit == id))
        {
            return new UnitStatus(UnitStatusKind.Moving, "Ferry → " + code(ferry.Destination));
        }

        foreach (RangedAttack attack in drafts.RangedAttacks.Where(draft => draft.Unit == id))
        {
            return new UnitStatus(UnitStatusKind.Acting, "Fire → " + code(attack.Target));
        }

        foreach (AirStrike strike in drafts.AirStrikes.Where(draft => draft.Unit == id))
        {
            return new UnitStatus(UnitStatusKind.Acting, "Strike → " + code(strike.Target));
        }

        foreach (AirDropOrder drop in drafts.AirDrops.Where(draft => draft.Unit == id))
        {
            return new UnitStatus(UnitStatusKind.Acting, "Air drop → " + code(drop.Target));
        }

        foreach (MissileLaunch launch in drafts.MissileLaunches.Where(draft => draft.Unit == id))
        {
            return new UnitStatus(UnitStatusKind.Acting, "Launch → " + code(launch.Target));
        }

        return order is null ? new UnitStatus(UnitStatusKind.Idle, IdleText) : OrderStatus(unit, order, code);
    }

    /// <summary>Gives the status that a standing order makes.</summary>
    /// <remarks>
    /// <para>Purpose: Holding on the unit's own hex is idle, except that Defend and Hold fire show their own names. A Defend order holding on another hex names it. Other orders move or act.</para>
    /// <para>When to use: By <see cref="StatusOf"/> when the unit has an order and no draft.</para>
    /// <para>Expected outcome: The unit's status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="order">The order.</param>
    /// <param name="code">Gives a hex's code.</param>
    private static UnitStatus OrderStatus(OwnUnit unit, StandingOrder order, Func<HexCell, string> code)
    {
        bool holding = order.Status == StandingOrderStatus.Holding;
        if (holding && (order.Target is null || order.Target == unit.Cell))
        {
            return order.Type switch
            {
                StandingOrderType.Defend => new UnitStatus(UnitStatusKind.Holding, "Defend"),
                StandingOrderType.HoldFire => new UnitStatus(UnitStatusKind.Holding, "Hold fire"),
                _ => new UnitStatus(UnitStatusKind.Idle, IdleText),
            };
        }

        if (holding && order.Type == StandingOrderType.Defend && order.Target is { } elsewhere)
        {
            return new UnitStatus(UnitStatusKind.Holding, "Defend → " + code(elsewhere));
        }

        return order.Type switch
        {
            StandingOrderType.Pursue => new UnitStatus(UnitStatusKind.Acting, "Pursuing"),
            StandingOrderType.Patrol => new UnitStatus(UnitStatusKind.Acting, "Patrolling"),
            StandingOrderType.HoldFire => new UnitStatus(UnitStatusKind.Holding, "Hold fire"),
            _ => new UnitStatus(UnitStatusKind.Moving, order.Target is { } target ? "Moving → " + code(target) : "Moving"),
        };
    }
}
