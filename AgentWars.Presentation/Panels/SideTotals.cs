using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Panels;

/// <summary>The totals of production, upkeep, reserved credits and fielded units that a seat's view shows.</summary>
/// <remarks>
/// <para>Purpose: One place for the sums that the top bar and the Build tab both show, so the two never disagree.</para>
/// <para>When to use: By <see cref="TopBarReadouts"/> and by the Build and Forces tabs.</para>
/// <para>Expected outcome: Plain whole numbers worked out from a view and its map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideTotals
{
    /// <summary>Sums the production of the hexes that some sides control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's production number: the urban cells of every controlled hex that is not on the neutral border, with damaged infrastructure counted first.</para>
    /// <para>When to use: For the Production readout and the Build tab's summary.</para>
    /// <para>Expected outcome: A number of zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="sides">The sides whose hexes count.</param>
    public static int Production(GameMap map, MatchView view, IReadOnlySet<SeatId> sides)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(sides);
        Dictionary<HexCell, HexInfrastructure> damaged = view.Damage.ToDictionary(row => row.Cell, row => row.Infrastructure);
        return view.Controllers
            .Where(control => control.Owner.Seat is { } holder && sides.Contains(holder))
            .Select(control => control.Cell)
            .Where(cell => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role != HexRole.NeutralBorder)
            .Sum(cell => Math.Max(0, damaged.TryGetValue(cell, out HexInfrastructure infra) ? infra.UrbanCells : map.Hexes[cell].Infrastructure.UrbanCells));
    }

    /// <summary>Sums the upkeep of the seat's mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: The credits per turn that the hired units cost.</para>
    /// <para>When to use: For the Credits readout and the Build tab's summary.</para>
    /// <para>Expected outcome: A number of zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    public static int Upkeep(GameMap map, MatchView view)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        bool tech = view.Settings.Bonuses.Tech != BonusLevel.Off;
        return view.Own.Units
            .Where(unit => unit.IsMercenary && MercenaryPrices.IsHireable(unit.Id.Type))
            .Sum(unit => MercenaryPrices.Upkeep(view.Settings, unit.Id.Type, tech && unit.BirthCell is { } cell && TechRules.IsAdvanced(map, cell)));
    }

    /// <summary>Sums the credits that hire orders hold back.</summary>
    /// <remarks>
    /// <para>Purpose: What the seat has set aside for hires that are not yet filled.</para>
    /// <para>When to use: For the Credits tip and the Build tab's summary.</para>
    /// <para>Expected outcome: A number of zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public static int Reserved(MatchView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Own.HireOrders.Sum(order => order.ReservedCredits);
    }

    /// <summary>Counts the seat's own fielded units of one type.</summary>
    /// <remarks>
    /// <para>Purpose: The numerator of a unit cap, which leaves mercenaries out as the top bar does.</para>
    /// <para>When to use: For the Build tab's cap meters and the Forces groups.</para>
    /// <para>Expected outcome: A number of zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="type">The unit type.</param>
    public static int Fielded(MatchView view, UnitType type)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Own.Units.Count(unit => !unit.IsMercenary && unit.Id.Type == type);
    }
}
