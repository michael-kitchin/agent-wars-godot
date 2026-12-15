using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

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
        List<TopBarReadout> readouts = [new("Production", ProductionSign + Count(production), "/turn", viewer is null ? ReadoutTips.AllSidesProduction : ReadoutTips.Production)];
        if (viewer is not null)
        {
            readouts.Add(Credits(map, view));
        }

        readouts.Add(new("Forces", Count(fielded), "/" + Count(cap), ReadoutTips.Forces(ForcesBreakdown(view, sideIds, mercenaries, caps, viewer is null ? Math.Max(1, sideIds.Count) : 1), viewer is null)));
        if (viewer is { } seat)
        {
            readouts.Add(Hold("Your home", controllers, HomeHexes(map, view, [seat]), seat, ReadoutTips.YourHome));
            if (view.CityCounts is { } counts && view.Settings.Victory.TurnLimit is not null)
            {
                readouts.Add(Cities(map, view, counts, seat));
            }
            else
            {
                SeatId[] enemies = [.. view.Seats.Where(summary => summary.Id != seat && summary.Knockout is null).Select(summary => summary.Id)];
                readouts.Add(Hold("Enemy homes", controllers, HomeHexes(map, view, enemies), seat, ReadoutTips.EnemyHomes));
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
    private static TopBarReadout Hold(string caption, Dictionary<HexCell, Owner> controllers, HashSet<HexCell> hexes, SeatId seat, string tip)
    {
        int held = hexes.Count(cell => controllers.TryGetValue(cell, out Owner owner) && owner.Seat == seat);
        return new TopBarReadout(caption, Count(held), "/" + Count(hexes.Count), tip);
    }

    /// <summary>Builds the cities readout.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how many city hexes the seat holds and its place among the active seats, with the tip that tells the rule.</para>
    /// <para>When to use: By the readout builder.</para>
    /// <para>Expected outcome: A readout whose tip lists every active seat's count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="counts">The city hexes each seat holds.</param>
    /// <param name="seat">The seat that looks.</param>
    private static TopBarReadout Cities(GameMap map, MatchView view, ImmutableArray<SeatCityCount> counts, SeatId seat)
    {
        SeatSummary[] active = [.. view.Seats.Where(summary => summary.Knockout is null)];
        int Of(SeatId id) => counts.FirstOrDefault(row => row.Seat == id)?.CityHexes ?? 0;
        int place = 1 + active.Count(other => Of(other.Id) > Of(seat));
        string lines = string.Join("; ", active.OrderByDescending(summary => Of(summary.Id)).ThenBy(summary => summary.Id.Number).Select(summary => string.Create(CultureInfo.InvariantCulture, $"{SideNames.Of(map, summary)}{(summary.Id == seat ? " (you)" : string.Empty)} {Of(summary.Id)}")));
        string tip = string.Create(CultureInfo.InvariantCulture, $"City hexes held. Most at the end of turn {view.Settings.Victory.TurnLimit} wins. A tie leaves no single winner. {lines}");
        return new TopBarReadout("Cities", string.Create(CultureInfo.InvariantCulture, $"{Count(Of(seat))} · {place} of {active.Length}"), string.Empty, tip);
    }

    /// <summary>Builds the credits readout.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the credits, the upkeep of the mercenaries and what is reserved for hires.</para>
    /// <para>When to use: By the readout builder.</para>
    /// <para>Expected outcome: A readout whose tip explains the amounts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="view">The seat's view.</param>
    private static TopBarReadout Credits(GameMap map, MatchView view)
    {
        bool tech = view.Settings.Bonuses.Tech != BonusLevel.Off;
        OwnUnit[] mercenaries = [.. view.Own.Units.Where(unit => unit.IsMercenary)];
        int upkeep = mercenaries
            .Where(unit => MercenaryPrices.IsHireable(unit.Id.Type))
            .Sum(unit => MercenaryPrices.Upkeep(unit.Id.Type, tech && unit.BirthCell is { } cell && TechRules.IsAdvanced(map, cell)));
        int pending = view.Own.HireOrders.Sum(order => order.ReservedCredits);
        return new TopBarReadout("Credits", CreditsSign + Count(view.Own.Credits), upkeep == 0 ? string.Empty : $" + {ReadoutTips.Amount(upkeep)}/turn", ReadoutTips.Credits(view.Own.Credits, upkeep, pending, mercenaries.Length));
    }

    /// <summary>Writes the forces tip.</summary>
    /// <remarks>
    /// <para>Purpose: Counts what the sides field of each unit type against the caps.</para>
    /// <para>When to use: By the forces readout.</para>
    /// <para>Expected outcome: The lines of the tip as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="sideIds">The seats of the side.</param>
    /// <param name="mercenaries">The mercenaries to leave out, or none.</param>
    /// <param name="caps">The unit caps.</param>
    /// <param name="sides">The number of sides.</param>
    private static string ForcesBreakdown(MatchView view, FrozenSet<SeatId> sideIds, IReadOnlySet<UnitId>? mercenaries, UnitCaps caps, int sides)
    {
        UnitType[] fielded =
        [
            .. (sideIds.Contains(view.Seat) ? view.Own.Units.Where(unit => !unit.IsMercenary).Select(unit => unit.Id.Type) : []),
            .. view.OtherUnits.Where(unit => unit.Owner.Seat is { } owner && sideIds.Contains(owner) && mercenaries?.Contains(unit.Id) != true).Select(unit => unit.Id.Type),
        ];
        (UnitType Type, string Name, int Cap)[] rows =
        [
            (UnitType.Infantry, "infantry", caps.Infantry),
            (UnitType.Armor, "armor", caps.Armor),
            (UnitType.Naval, "naval", caps.Naval),
            (UnitType.Air, "air", caps.Air),
            (UnitType.Missile, "missile", caps.Missile),
        ];
        return string.Join(", ", rows.Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.Name} {Count(fielded.Count(type => type == row.Type))} of {Count(row.Cap * sides)}")));
    }

    private static string Count(int value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
