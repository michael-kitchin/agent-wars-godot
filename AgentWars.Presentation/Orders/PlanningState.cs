using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Orders;

/// <summary>Builds a match state from what one seat knows, so the core's order checks can run in the client.</summary>
/// <remarks>
/// <para>Purpose: The client answers a double-click at once by running the core's own rules on a state rebuilt from the seat's view. A second copy of the rules could disagree with the host.</para>
/// <para>When to use: Once per view, before the first check. Never build it per pointer move.</para>
/// <para>Expected outcome: A state that holds only what the view knows. It is a guess made for previews, so it must never be resolved, saved or sent. Its seed is 0, and nothing may roll a die on it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlanningState
{
    /// <summary>Rebuilds a state from one seat's view.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the order checks the units, control, damage, fortifications, orders, queues and sightings that the seat knows. Other seats get no sightings. An enemy unit's birth hex is unknown, so its hex stands in for it.</para>
    /// <para>When to use: When a view arrives and the player starts to plan.</para>
    /// <para>Expected outcome: A state with the view's turn, phase and settings. Printed infrastructure counts fill every hex, with the damage the view knows in place of the damaged ones. A fortified hex holds as many tactical cells as the view says, which is all a check reads.</para>
    /// <para>Exceptions: Throws <see cref="InvalidOperationException"/> when a seat of the view has no home on the map.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The seat's view.</param>
    public static MatchState From(GameMap map, MatchView view)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ImmutableArray<MatchSeat> seats = [.. view.Seats.Select(summary => SeatOf(map, view, summary))];
        Owner viewer = Owner.Of(view.Seat);
        IEnumerable<MatchUnit> own = view.Own.Units.Select(unit => new MatchUnit(unit.Id, viewer, unit.Cell, OriginAt(map, unit.BirthCell ?? unit.Cell), unit.DisplayOrder) { FormedTurn = unit.FormedTurn, IsMercenary = unit.IsMercenary, Carrier = unit.Carrier, StepsLost = unit.StepsLost });
        IEnumerable<MatchUnit> seen = view.OtherUnits.Select(unit => new MatchUnit(unit.Id, unit.Owner, unit.Cell, OriginAt(map, unit.Cell), unit.DisplayOrder) { StepsLost = unit.StepsLost });
        ImmutableSortedDictionary<HexCell, HexInfrastructure> infrastructure = map.Hexes.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value.Infrastructure);
        foreach (HexDamage damage in view.Damage)
        {
            infrastructure = infrastructure.SetItem(damage.Cell, damage.Infrastructure);
        }

        return new MatchState(view.MapId, 0, view.Settings, seats, [.. own, .. seen])
        {
            TurnNumber = view.TurnNumber,
            Phase = view.Phase,
            Result = view.Result,
            ServiceRecords = view.Own.Units.Where(unit => unit.Service is not null).ToImmutableSortedDictionary(unit => unit.Id, unit => unit.Service!),
            Control = view.Controllers.ToImmutableSortedDictionary(control => control.Cell, control => control.Owner),
            Infrastructure = infrastructure,
            Production = view.Own.Queues.ToImmutableSortedDictionary(plan => plan.Cell, plan => new HexProduction(plan.Queue, plan.StoredPoints, plan.KeepBuilding)),
            FortifiedCells = view.Fortifications.ToImmutableSortedDictionary(item => item.Cell, item => FortifiedCellsOf(map, item)),
            StandingOrders = view.Own.StandingOrders.ToImmutableSortedDictionary(order => order.Unit, order => order),
        };
    }

    /// <summary>Builds one seat of the guessed state.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer's seat gets its credits, hires, last report and sightings, and every other seat gets none.</para>
    /// <para>When to use: By <see cref="From"/>.</para>
    /// <para>Expected outcome: A seat with the summary's code, home, nickname, knockout and place.</para>
    /// <para>Exceptions: Throws <see cref="InvalidOperationException"/> when the home is not on the map.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="summary">The seat's summary.</param>
    private static MatchSeat SeatOf(GameMap map, MatchView view, SeatSummary summary)
    {
        HomeRegion home = map.Homes.FirstOrDefault(candidate => string.Equals(candidate.Id, summary.HomeId, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"The map has no home {summary.HomeId}.");
        var seat = new MatchSeat(summary.Id, summary.Kind, summary.Code, home, null) { Nickname = summary.Nickname, Knockout = summary.Knockout, Place = summary.Place };
        if (summary.Id != view.Seat)
        {
            return seat;
        }

        return seat with
        {
            Credits = view.Own.Credits,
            HireOrders = view.Own.HireOrders,
            LastTurn = view.Own.LastTurn,
            Intel = new SeatIntel(
                view.HexSightings.ToImmutableSortedDictionary(sighting => sighting.Cell, sighting => new HexIntel(sighting.IsVisible, sighting.LastSeenTurn)),
                view.UnitSightings.ToImmutableSortedDictionary(intel => intel.Unit, intel => intel)),
        };
    }

    /// <summary>Builds a stand-in origin for a unit.</summary>
    /// <remarks>
    /// <para>Purpose: A check reads a unit's birth hex only for weather. Everything else about the origin is unused.</para>
    /// <para>When to use: By <see cref="From"/>, for every unit.</para>
    /// <para>Expected outcome: An origin at the given hex with that hex's terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The birth hex, or the unit's own hex when its birth is unknown.</param>
    private static UnitOrigin OriginAt(GameMap map, HexCell cell) =>
        new(cell, null, map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Terrain : TerrainKind.Plains, false);

    /// <summary>Picks as many tactical cells as a hex has fortified.</summary>
    /// <remarks>
    /// <para>Purpose: A view gives only the count, and a check only reads the count.</para>
    /// <para>When to use: By <see cref="From"/>, for each fortified hex.</para>
    /// <para>Expected outcome: The first cells of the hex in cell order, as many as the count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="fortified">The hex and its count.</param>
    private static ImmutableSortedSet<HexCell> FortifiedCellsOf(GameMap map, HexFortification fortified) =>
        [.. HexGrid.Children(fortified.Cell, map.Profile.Resolutions.Tactical).Order().Take(fortified.Count)];
}
