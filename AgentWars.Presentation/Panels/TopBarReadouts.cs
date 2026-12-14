using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Panels;

/// <summary>Works out the numbers in the top bar's readouts.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's top-bar statistics (<c>topBarStats.ts</c>) so that the Godot bar only draws them: production per turn, credits, units fielded against the cap, the hexes held of this seat's home and of the enemy homes, and the city hexes of a match with a turn limit.</para>
/// <para>When to use: By <see cref="TopBarModel.Create"/>.</para>
/// <para>Expected outcome: Production and Forces for every side still playing while nobody is the viewer, and no home or credits readout then. Mercenaries do not count as fielded, as in the reference. The credits readout has no upkeep suffix, because a view does not say where a unit was raised.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TopBarReadouts
{
    /// <summary>The reference's hammers-and-pick sign before an amount of production, with its text selector.</summary>
    private const string ProductionSign = "⚒︎";

    /// <summary>The reference's credits sign.</summary>
    private const string CreditsSign = "¤";

    /// <summary>Builds the readouts of a view.</summary>
    /// <remarks>
    /// <para>Purpose: One list in the reference's order.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: Production, then Credits for a viewer, Forces, Your home and Enemy homes for a viewer, or Cities instead of Enemy homes in a match with a turn limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The seat whose numbers to show, or null for every side still playing.</param>
    /// <param name="mercenaries">The hired units of other owners, where the caller knows them. They do not count toward Forces. Null when nobody does.</param>
    public static ImmutableArray<TopBarReadout> Create(GameMap map, MatchView view, SeatId? viewer, IReadOnlySet<UnitId>? mercenaries = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ImmutableArray<SeatSummary> sides = viewer is { } own ? [.. view.Seats.Where(seat => seat.Id == own)] : [.. view.Seats.Where(seat => seat.Knockout is null)];
        FrozenSet<SeatId> sideIds = sides.Select(seat => seat.Id).ToFrozenSet();
        Dictionary<HexCell, Owner> controllers = view.Controllers.ToDictionary(control => control.Cell, control => control.Owner);
        Dictionary<HexCell, HexInfrastructure> damaged = view.Damage.ToDictionary(row => row.Cell, row => row.Infrastructure);
        int production = controllers
            .Where(pair => pair.Value.Seat is { } holder && sideIds.Contains(holder))
            .Select(pair => pair.Key)
            .Where(cell => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role != HexRole.NeutralBorder)
            .Sum(cell => Math.Max(0, damaged.TryGetValue(cell, out HexInfrastructure infra) ? infra.UrbanCells : map.Hexes[cell].Infrastructure.UrbanCells));
        UnitCaps caps = UnitCaps.ForSize(view.Settings.Size);
        int cap = (caps.Infantry + caps.Armor + caps.Naval + caps.Air + caps.Missile) * (viewer is null ? Math.Max(1, sideIds.Count) : 1);
        int fielded = FieldedBy(view, sideIds, mercenaries);
        List<TopBarReadout> readouts = [new("Production", ProductionSign + Count(production), "/turn")];
        if (viewer is not null)
        {
            readouts.Add(new("Credits", CreditsSign + Count(view.Own.Credits)));
        }

        readouts.Add(new("Forces", Count(fielded), "/" + Count(cap)));
        if (viewer is { } seat)
        {
            readouts.Add(Hold("Your home", controllers, HomeHexes(map, view, [seat]), seat));
            if (view.CityCounts is { } counts)
            {
                readouts.Add(Cities(view, counts, seat));
            }
            else
            {
                SeatId[] enemies = [.. view.Seats.Where(summary => summary.Id != seat && summary.Knockout is null).Select(summary => summary.Id)];
                readouts.Add(Hold("Enemy homes", controllers, HomeHexes(map, view, enemies), seat));
            }
        }

        return [.. readouts];
    }

    /// <summary>Counts the units that the given sides have fielded.</summary>
    /// <remarks>
    /// <para>Purpose: The Forces numerator.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Own units that are not mercenaries, and other seats' units that the view lists and that are not among the named mercenaries. A seen unit does not say whether it was hired, so without names another seat's mercenaries count here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="sideIds">The sides to count.</param>
    /// <param name="mercenaries">The hired units of other owners, or null when nobody knows them.</param>
    private static int FieldedBy(MatchView view, FrozenSet<SeatId> sideIds, IReadOnlySet<UnitId>? mercenaries) =>
        (sideIds.Contains(view.Seat) ? view.Own.Units.Count(unit => !unit.IsMercenary) : 0)
        + view.OtherUnits.Count(unit => unit.Owner.Seat is { } owner && sideIds.Contains(owner) && mercenaries?.Contains(unit.Id) != true);

    /// <summary>Lists the home hexes of some seats.</summary>
    /// <remarks>
    /// <para>Purpose: The hexes whose control the home readouts count.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Each seat's home region hexes, without repeats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view, which names each seat's home.</param>
    /// <param name="seats">The seats.</param>
    private static HashSet<HexCell> HomeHexes(GameMap map, MatchView view, IEnumerable<SeatId> seats)
    {
        HashSet<string> homeIds = [.. view.Seats.Where(summary => seats.Contains(summary.Id)).Select(summary => summary.HomeId)];
        return [.. map.Homes.Where(home => homeIds.Contains(home.Id)).SelectMany(home => home.Hexes)];
    }

    /// <summary>Builds a "held of all" readout.</summary>
    /// <remarks>
    /// <para>Purpose: Your home and Enemy homes.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The hexes of the region that the seat controls, over the region's hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="caption">The caption.</param>
    /// <param name="controllers">Who holds each hex.</param>
    /// <param name="hexes">The region's hexes.</param>
    /// <param name="seat">The seat that holds.</param>
    private static TopBarReadout Hold(string caption, Dictionary<HexCell, Owner> controllers, HashSet<HexCell> hexes, SeatId seat)
    {
        int held = hexes.Count(cell => controllers.TryGetValue(cell, out Owner owner) && owner.Seat == seat);
        return new TopBarReadout(caption, Count(held), "/" + Count(hexes.Count));
    }

    /// <summary>Builds the Cities readout of a match with a turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: "held · N of M", where N is the seat's place by city hexes among the sides still in.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Tied seats share a place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="counts">The city counts.</param>
    /// <param name="seat">The seat.</param>
    private static TopBarReadout Cities(MatchView view, ImmutableArray<SeatCityCount> counts, SeatId seat)
    {
        SeatId[] active = [.. view.Seats.Where(summary => summary.Knockout is null).Select(summary => summary.Id)];
        int Of(SeatId id) => counts.FirstOrDefault(row => row.Seat == id)?.CityHexes ?? 0;
        int place = 1 + active.Count(other => Of(other) > Of(seat));
        return new TopBarReadout("Cities", string.Create(CultureInfo.InvariantCulture, $"{Count(Of(seat))} · {place} of {active.Length}"));
    }

    /// <summary>Spells a number with thousands separators.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes <c>toLocaleString('en-US')</c>.</para>
    /// <para>When to use: For every number in a readout.</para>
    /// <para>Expected outcome: "1,029".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    private static string Count(int value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
