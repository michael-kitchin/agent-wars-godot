using AgentWars.Core.Terrain;
using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Board;

/// <summary>What the map draws for one view.</summary>
/// <remarks>
/// <para>Purpose: Turns a seat's view (or the view of every side) into piles, marks, last-seen markers and cell looks, so the Godot layers only copy values.</para>
/// <para>When to use: Build one with <see cref="Create"/> each time a view arrives, and read it from the loading and drawing code.</para>
/// <para>Expected outcome: An immutable board. With a null viewer nothing reads the view's own seat or private data, and nothing is fogged.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapBoard : IUnitBoard
{
    /// <summary>The border of a home hex that nobody holds or whose holder the seat does not know, and the walls of a fortified hex with such a holder.</summary>
    private static readonly RgbColor UnknownBorder = RgbColor.FromHex("B0B0B0");

    /// <summary>The home line of a hex that several homes share.</summary>
    private static readonly RgbColor SharedHome = RgbColor.FromHex("222222");

    /// <summary>The map the board lies on.</summary>
    private readonly GameMap _map;

    /// <summary>The controller of each known hex.</summary>
    private readonly FrozenDictionary<HexCell, Owner> _controllers;

    /// <summary>The seats whose home holds each home hex.</summary>
    private readonly FrozenDictionary<HexCell, ImmutableArray<SeatId>> _homeSeats;

    /// <summary>The hexes that the viewer sees now.</summary>
    private readonly FrozenSet<HexCell> _visible;

    /// <summary>The seats that an AI commander plays.</summary>
    private readonly FrozenSet<SeatId> _aiSeats;

    /// <summary>The hexes that the viewer has explored, when fog is on.</summary>
    private readonly FrozenSet<HexCell> _explored;

    /// <summary>Whether hexes that the viewer does not see are drawn fogged.</summary>
    private readonly bool _fog;

    /// <summary>The pile of each hex that has one.</summary>
    private readonly FrozenDictionary<HexCell, UnitPile> _pileByCell;

    /// <summary>Creates a board from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> gathers the parts, and this keeps them.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="viewer">The viewer, or null for every side.</param>
    /// <param name="view">The view.</param>
    /// <param name="piles">The piles.</param>
    /// <param name="observing">Whether the viewer is an observer who looks as that seat.</param>
    private MapBoard(GameMap map, SeatId? viewer, MatchView view, ImmutableArray<UnitPile> piles, bool observing)
    {
        _map = map;
        Viewer = viewer;
        IsObserving = observing;
        _fog = viewer is not null && view.Settings.FogOfWar;
        _controllers = view.Controllers.ToFrozenDictionary(control => control.Cell, control => control.Owner);
        _homeSeats = HomeSeatsOf(map, view);
        _aiSeats = view.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => seat.Id).ToFrozenSet();
        _visible = view.HexSightings.Where(sighting => sighting.IsVisible).Select(sighting => sighting.Cell).ToFrozenSet();
        _explored = view.HexSightings.Select(sighting => sighting.Cell).ToFrozenSet();
        Piles = piles;
        YearShare = SeasonLight.ShareFor(map, view);
        _pileByCell = piles.ToFrozenDictionary(pile => pile.Cell);
        Marks = MarksFor(map, view, IsExplored);
        LastSeen = viewer is null ? [] : LastSeenFor(view, piles, _visible);
    }

    /// <summary>Tells whether an owner's unit symbols are drawn mirrored.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws its one human unmirrored and every other owner mirrored. Here a human seat is unmirrored and every AI seat and Neutral is mirrored, whoever looks.</para>
    /// <para>When to use: When drawing a coin's symbol.</para>
    /// <para>Expected outcome: False for a human seat, true for an AI seat and for Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public bool IsMirrored(Owner owner) => owner.Seat is not { } seat || _aiSeats.Contains(seat);

    /// <summary>The seat whose view this is, or null for every side.</summary>
    /// <remarks>
    /// <para>Purpose: Colors and ordering depend on who looks.</para>
    /// <para>When to use: When a layer needs to tell the viewer's units from the others.</para>
    /// <para>Expected outcome: The seat, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Viewer { get; }

    /// <summary>Whether the viewer only watches, looking as <see cref="Viewer"/> or as every side.</summary>
    /// <remarks>
    /// <para>Purpose: An observer who looks as a seat sees what the seat sees, but may not select its units or give orders.</para>
    /// <para>When to use: By the input and the panels, before they act for the viewer.</para>
    /// <para>Expected outcome: False for a seat that plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsObserving { get; }

    /// <summary>The unit piles, one for each hex that holds a unit the viewer sees.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the unit layer.</para>
    /// <para>When to use: When drawing coins.</para>
    /// <para>Expected outcome: Piles in the order of their hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitPile> Piles { get; }

    /// <summary>The hexes that carry marks.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the mark layer.</para>
    /// <para>When to use: When drawing city, airport, seaport, rubble marks and walls.</para>
    /// <para>Expected outcome: One entry for each hex that has a city, airport, seaport or fortification.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexMarks> Marks { get; }

    /// <summary>The enemy sightings that are no longer current.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the muted markers.</para>
    /// <para>When to use: When drawing last-seen markers.</para>
    /// <para>Expected outcome: Empty when every side is shown. A hex that is visible now has no marker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<LastSeenGroup> LastSeen { get; }

    /// <summary>Builds the board of a view.</summary>
    /// <remarks>
    /// <para>Purpose: One place decides who stands where and in what order.</para>
    /// <para>When to use: Each time a view arrives.</para>
    /// <para>Expected outcome: A board. Own units and seen units are joined, and aboard units stay in their hex's list.</para>
    /// <para>Exceptions: Throws <see cref="ArgumentException"/> when a viewer is given that is not the seat the view is for.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view to read.</param>
    /// <param name="viewer">The viewing seat, or null for every side.</param>
    /// <param name="observing">Whether the viewer only watches.</param>
    /// <param name="mercenaries">The hired units of other owners, where the caller knows them. Null when nobody does, because a view does not say.</param>
    public static MapBoard Create(GameMap map, MatchView view, SeatId? viewer, bool observing = false, IReadOnlySet<UnitId>? mercenaries = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        if (viewer is { } seat && seat != view.Seat)
        {
            throw new ArgumentException("The viewer must be the seat that the view is for.", nameof(viewer));
        }

        List<BoardUnit> units = [];
        if (viewer is { } own)
        {
            Owner owner = Owner.Of(own);
            units.AddRange(view.Own.Units.Select(unit => new BoardUnit(unit.Id, owner, unit.Cell, unit.DisplayOrder) { OriginCode = unit.OriginCode, IsMercenary = unit.IsMercenary, Carrier = unit.Carrier, StepsLost = unit.StepsLost, Crack = CrackLevels.Of(view.Settings, unit.Id.Type, unit.StepsLost) }));
        }

        units.AddRange(view.OtherUnits.Select(unit => new BoardUnit(unit.Id, unit.Owner, unit.Cell, unit.DisplayOrder) { OriginCode = unit.OriginCode, IsMercenary = mercenaries?.Contains(unit.Id) == true, StepsLost = unit.StepsLost, Crack = CrackLevels.Of(view.Settings, unit.Id.Type, unit.StepsLost) }));
        ImmutableArray<UnitPile> piles =
        [
            .. units.GroupBy(unit => unit.Cell)
                .Select(group => PileOf(group.Key, group, viewer))
                .OrderBy(pile => pile.Cell),
        ];
        return new MapBoard(map, viewer, view, piles, observing || viewer is null);
    }

    /// <summary>Orders units into the pile of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: The board and the playback script must order a pile the same way.</para>
    /// <para>When to use: By <see cref="Create"/> and by the playback script.</para>
    /// <para>Expected outcome: A pile ordered by owner, type, number and ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="units">The units in it.</param>
    /// <param name="viewer">The viewer, or null.</param>
    internal static UnitPile PileOf(HexCell cell, IEnumerable<BoardUnit> units, SeatId? viewer) =>
        new(cell, [.. units.OrderBy(unit => OwnerRank(unit.Owner, viewer)).ThenBy(unit => TypeRank(unit.Type)).ThenBy(unit => unit.DisplayOrder).ThenBy(unit => unit.Id)]);

    /// <summary>Tells whether another board draws the same picture.</summary>
    /// <remarks>
    /// <para>Purpose: A replay builds the board before a turn and the board after the last turn from two reads, and they are mostly equal. Drawing the same picture again stops it for a moment.</para>
    /// <para>When to use: Before a board is shown in place of another one.</para>
    /// <para>Expected outcome: True when the map, the viewer, the territory, the homes, the sight, the units and the marks are equal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board.</para>
    /// </remarks>
    /// <param name="other">The other board.</param>
    public bool LooksLike(MapBoard other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return ReferenceEquals(this, other) ||
            (ReferenceEquals(_map, other._map) && YearShare.Equals(other.YearShare) && Viewer == other.Viewer && IsObserving == other.IsObserving && _fog == other._fog &&
            _visible.SetEquals(other._visible) && _explored.SetEquals(other._explored) && _aiSeats.SetEquals(other._aiSeats) &&
            _controllers.Count == other._controllers.Count && _controllers.All(pair => other._controllers.TryGetValue(pair.Key, out Owner owner) && owner == pair.Value) &&
            _homeSeats.Count == other._homeSeats.Count && _homeSeats.All(pair => other._homeSeats.TryGetValue(pair.Key, out ImmutableArray<SeatId> seats) && seats.SequenceEqual(pair.Value)) &&
            Piles.Length == other.Piles.Length && Piles.Zip(other.Piles).All(pair => pair.First.Cell == pair.Second.Cell && pair.First.Units.SequenceEqual(pair.Second.Units)) &&
            Marks.SequenceEqual(other.Marks) &&
            LastSeen.Length == other.LastSeen.Length && LastSeen.Zip(other.LastSeen).All(pair => pair.First.Cell == pair.Second.Cell && pair.First.Opacity.Equals(pair.Second.Opacity) && pair.First.Units.SequenceEqual(pair.Second.Units)));
    }

    /// <summary>Gives the pile of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Selection and the callout look piles up by hex.</para>
    /// <para>When to use: When a hex is clicked or a pile's hex is known.</para>
    /// <para>Expected outcome: The pile, or null when the viewer sees no unit there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public UnitPile? PileAt(HexCell cell) => _pileByCell.GetValueOrDefault(cell);

    /// <summary>The map the board lies on.</summary>
    /// <remarks>
    /// <para>Purpose: The airport and seaport glyphs of the close view read the map's tactical cells.</para>
    /// <para>When to use: By the infrastructure marks.</para>
    /// <para>Expected outcome: The map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map => _map;

    /// <summary>The place in the year of the board's date, for the light of the season.</summary>
    /// <remarks>
    /// <para>Purpose: The light follows the date that the top bar shows (<see cref="SeasonLight.ShareFor"/>).</para>
    /// <para>When to use: When the map shows the board.</para>
    /// <para>Expected outcome: A share from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double YearShare { get; }

    /// <summary>Tells whether the viewer has explored a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Airport and seaport glyphs show only on hexes that the seat has explored. With fog off, or for every side, every hex counts as explored.</para>
    /// <para>When to use: When choosing which hexes get glyphs.</para>
    /// <para>Expected outcome: True for an explored hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool IsExplored(HexCell cell) => !_fog || _explored.Contains(cell);

    /// <summary>Gives how a hex is drawn on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Joins terrain color, the territory border, the home line, whether the hex is explored, and selection into one look. The ground color is never a side's color: the border glow is drawn over it.</para>
    /// <para>When to use: For every hex when a view arrives, and when the selected hex changes.</para>
    /// <para>Expected outcome: The terrain's color. A hex whose controller the seat knows has a border in the controller's map color, or in the Neutral outline color for Neutral. A home hex always has a border, gray when nobody holds it or the seat does not know, and a dashed line in its seat's map color, or dark gray when several homes share it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="selected">Whether it is the selected hex.</param>
    public CellLook LookOf(HexCell cell, bool selected)
    {
        bool explored = IsExplored(cell) && _map.Hexes.ContainsKey(cell);
        RgbColor ground = !_map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? TerrainPalette.OffMap : explored ? GroundColors.Of(_map)[cell] : TerrainPalette.Unexplored;
        TerrainKind? terrain = hex is not null && explored ? TerrainPalette.MaterialKindOf(cell, hex.Terrain) : null;
        // A hex that fog hides from the viewer now, though it was explored.
        bool dimmed = _fog && explored && !_visible.Contains(cell);
        bool known = _controllers.TryGetValue(cell, out Owner controller);
        ImmutableArray<SeatId> homes = _homeSeats.GetValueOrDefault(cell, []);
        if (!known && homes.IsEmpty)
        {
            return new CellLook { Ground = ground, Side = default, HasBorder = false, Explored = explored, Selected = selected, Terrain = terrain, Dimmed = dimmed };
        }

        RgbColor border = !known ? UnknownBorder : SeatPalettes.Of(controller).Outline;
        if (known && controller.Seat is not null)
        {
            border = SeatPalettes.Of(controller).Map;
        }

        RgbColor home = homes.Length == 1 ? SeatPalettes.Of(homes[0]).Map : SharedHome;
        return new CellLook { Ground = ground, Side = border, HasBorder = true, Explored = explored, Selected = selected, Home = home, HasHome = !homes.IsEmpty, Terrain = terrain, Dimmed = dimmed };
    }

    /// <summary>Gives a hex's controller as this seat knows it.</summary>
    /// <param name="cell">The hex.</param>
    /// <returns>The controller, or null for a hex that no side controls or that the seat does not know.</returns>
    public Owner? ControllerOf(HexCell cell) => _controllers.TryGetValue(cell, out Owner controller) ? controller : null;

    /// <summary>Lists the seats whose home holds each home hex.</summary>
    /// <remarks>
    /// <para>Purpose: The dashed home line shows whose home a hex is.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: One entry per home hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    private static FrozenDictionary<HexCell, ImmutableArray<SeatId>> HomeSeatsOf(GameMap map, MatchView view)
    {
        var seats = new Dictionary<HexCell, List<SeatId>>();
        foreach (SeatSummary summary in view.Seats.OrderBy(seat => seat.Id.Number))
        {
            HomeRegion? region = map.Homes.FirstOrDefault(home => string.Equals(home.Id, summary.HomeId, StringComparison.Ordinal));
            foreach (HexCell cell in region?.Hexes ?? [])
            {
                if (!seats.TryGetValue(cell, out List<SeatId>? list))
                {
                    seats[cell] = list = [];
                }

                list.Add(summary.Id);
            }
        }

        return seats.ToFrozenDictionary(pair => pair.Key, pair => pair.Value.ToImmutableArray());
    }

    /// <summary>Ranks an owner in a pile.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer's units come first, then the other seats in order, then Neutral.</para>
    /// <para>When to use: When ordering the units of a hex.</para>
    /// <para>Expected outcome: 0 for the viewer, the seat number for another seat, and a large number for Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    /// <param name="viewer">The viewer, or null.</param>
    private static int OwnerRank(Owner owner, SeatId? viewer) =>
        owner.Seat is not { } seat ? int.MaxValue : seat == viewer ? 0 : seat.Number;

    /// <summary>Ranks a unit type in a pile.</summary>
    /// <remarks>
    /// <para>Purpose: Naval, then air, armor, infantry and missile.</para>
    /// <para>When to use: When ordering the units of a hex.</para>
    /// <para>Expected outcome: 0 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    private static int TypeRank(UnitType type) => type switch
    {
        UnitType.Naval => 0,
        UnitType.Air => 1,
        UnitType.Armor => 2,
        UnitType.Infantry => 3,
        _ => 4,
    };

    /// <summary>Lists the hexes that carry marks.</summary>
    /// <remarks>
    /// <para>Purpose: Combines the printed counts, the damage the viewer knows and the fortified counts.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: One entry for each hex with a city, airport, seaport or fortification.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="explored">Whether a hex is explored. An unexplored hex has no marks, because the walls would tell its urban cells.</param>
    private static ImmutableArray<HexMarks> MarksFor(GameMap map, MatchView view, Func<HexCell, bool> explored)
    {
        Dictionary<HexCell, HexInfrastructure> damaged = view.Damage.ToDictionary(damage => damage.Cell, damage => damage.Infrastructure);
        Dictionary<HexCell, int> fortified = view.Fortifications.ToDictionary(item => item.Cell, item => item.Count);
        Dictionary<HexCell, Owner> controllers = view.Controllers.ToDictionary(control => control.Cell, control => control.Owner);
        ImmutableArray<HexMarks>.Builder marks = ImmutableArray.CreateBuilder<HexMarks>();
        foreach (StrategicHex hex in map.Hexes.Values)
        {
            if (!explored(hex.Cell))
            {
                continue;
            }

            HexInfrastructure start = hex.Infrastructure;
            int count = fortified.GetValueOrDefault(hex.Cell);
            if (start.UrbanCells == 0 && start.Airports == 0 && start.Seaports == 0 && count == 0)
            {
                continue;
            }

            marks.Add(new HexMarks(hex.Cell, start, damaged.GetValueOrDefault(hex.Cell, start), count, FortificationOutline.Level(count, start.UrbanCells), controllers.TryGetValue(hex.Cell, out Owner controller) ? SeatPalettes.Of(controller).Map : UnknownBorder));
        }

        return marks.ToImmutable();
    }

    /// <summary>Lists the enemy sightings that are no longer current.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that was seen and is not seen now stays on the map as a muted marker until its hex is seen again.</para>
    /// <para>When to use: By the constructor, when there is a viewer.</para>
    /// <para>Expected outcome: One entry per hex, leaving out hexes that are visible, hexes that hold a pile the viewer sees, and the viewer's own units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="piles">The current piles.</param>
    /// <param name="visible">The hexes visible now.</param>
    private static ImmutableArray<LastSeenGroup> LastSeenFor(MatchView view, ImmutableArray<UnitPile> piles, FrozenSet<HexCell> visible)
    {
        HashSet<UnitId> present = [.. piles.SelectMany(pile => pile.Units).Select(unit => unit.Id)];
        return
        [
            .. view.UnitSightings
                .Where(sighting => !sighting.IsCurrent && sighting.Owner != Owner.Of(view.Seat) && !visible.Contains(sighting.Cell) && !present.Contains(sighting.Unit))
                .GroupBy(sighting => sighting.Cell)
                .OrderBy(group => group.Key)
                .Select(group => (Cell: group.Key, Age: view.TurnNumber - group.Max(sighting => sighting.LastSeenTurn), Units: group.OrderBy(sighting => sighting.Unit).ToImmutableArray()))
                .Where(group => group.Age <= 2)
                .Select(group => new LastSeenGroup(group.Cell, group.Units, group.Age <= 1 ? 0.5 : 0.3)),
        ];
    }
}
