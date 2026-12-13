using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Orders;

/// <summary>Lists the queued orders for the Orders tab.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>orderRowDetail</c> and <c>orderTargetHexCode</c>: four groups, and for each order the unit's name and a line such as "→ E5 · 1h".</para>
/// <para>When to use: When a draft is added or removed, and when a view arrives.</para>
/// <para>Expected outcome: Every standing march and every draft in exactly one of the four groups, in the order of the view's units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderRows
{
    /// <summary>Gives the heading of a group.</summary>
    /// <remarks>
    /// <para>Purpose: The tab shows the heading and a count.</para>
    /// <para>When to use: When drawing a group.</para>
    /// <para>Expected outcome: Movement, Ranged attacks, Air strikes or Missile launches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="group">The group.</param>
    public static string HeadingOf(OrderGroup group) => group switch
    {
        OrderGroup.Movement => "Movement",
        OrderGroup.RangedAttacks => "Ranged attacks",
        OrderGroup.AirStrikes => "Air strikes",
        _ => "Missile launches",
    };

    /// <summary>Gives the label of a strike's target type.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>AIR_STRIKE_TARGET_TYPE_LABELS</c>.</para>
    /// <para>When to use: In the detail of a strike row and on the strike buttons.</para>
    /// <para>Expected outcome: Enemy Units, Production, Airports or Seaports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The target type.</param>
    public static string LabelOf(StrikeTarget target) => target switch
    {
        StrikeTarget.Urban => "Production",
        StrikeTarget.Airport => "Airports",
        StrikeTarget.Seaport => "Seaports",
        _ => "Enemy Units",
    };

    /// <summary>Lists the four groups with their rows.</summary>
    /// <remarks>
    /// <para>Purpose: The Orders tab draws these groups from top to bottom, with "None" for an empty one.</para>
    /// <para>When to use: Whenever the tab refreshes.</para>
    /// <para>Expected outcome: Four lists, indexed by <see cref="OrderGroup"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="drafts">The drafts of this turn.</param>
    public static ImmutableArray<ImmutableArray<OrderRow>> Of(GameMap map, MatchView view, OrderDrafts drafts)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(drafts);
        FrozenDictionary<HexCell, string> codes = HexCodes.For(map);
        FrozenDictionary<UnitId, OwnUnit> units = view.Own.Units.ToFrozenDictionary(unit => unit.Id);
        OrderRow Row(OrderGroup group, UnitId unit, HexCell target, string? note, bool isDraft)
        {
            units.TryGetValue(unit, out OwnUnit? own);
            return new OrderRow(group, unit, UnitLabels.Of(unit), own?.OriginCode, Detail(codes.GetValueOrDefault(target), own is null ? null : HexRange.Distance(own.Cell, target), note), isDraft);
        }

        return
        [
            [
                .. view.Own.StandingOrders
                    .Where(order => order.Type == StandingOrderType.March && order.Target is not null)
                    .Select(order => Row(OrderGroup.Movement, order.Unit, order.Target!.Value, null, false)),
                .. drafts.Ferries.Select(order => Row(OrderGroup.Movement, order.Unit, order.Destination, "Ferry", true)),
            ],
            [.. drafts.RangedAttacks.Select(order => Row(OrderGroup.RangedAttacks, order.Unit, order.Target, null, true))],
            [
                .. drafts.AirStrikes.Select(order => Row(OrderGroup.AirStrikes, order.Unit, order.Target, LabelOf(order.TargetType), true)),
                .. drafts.AirDrops.Select(order => Row(OrderGroup.AirStrikes, order.Unit, order.Target, "Air drop", true)),
            ],
            [.. drafts.MissileLaunches.Select(order => Row(OrderGroup.MissileLaunches, order.Unit, order.Target, null, true))],
        ];
    }

    /// <summary>Counts every queued order.</summary>
    /// <remarks>
    /// <para>Purpose: The tab and Ready say how many orders are queued.</para>
    /// <para>When to use: After <see cref="Of"/>.</para>
    /// <para>Expected outcome: The number of rows in all groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The groups from <see cref="Of"/>.</param>
    public static int CountOf(ImmutableArray<ImmutableArray<OrderRow>> groups) => groups.Sum(rows => rows.Length);

    /// <summary>Formats the second line of a row.</summary>
    /// <remarks>
    /// <para>Purpose: An arrow, the target's two-character code, a dot, the distance in hexes and a note. A code or distance that cannot be found is left out.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Text such as "→ E5 · 1h · Ferry".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The target's hex code, or null.</param>
    /// <param name="distance">The distance in hexes, or null.</param>
    /// <param name="note">The note, or null.</param>
    public static string Detail(string? code, int? distance, string? note)
    {
        List<string> parts = [];
        if (!string.IsNullOrEmpty(code))
        {
            parts.Add(code);
        }

        if (distance is { } hexes)
        {
            parts.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{hexes}h"));
        }

        if (!string.IsNullOrEmpty(note))
        {
            parts.Add(note);
        }

        return parts.Count == 0 ? "→" : "→ " + string.Join(" · ", parts);
    }
}
