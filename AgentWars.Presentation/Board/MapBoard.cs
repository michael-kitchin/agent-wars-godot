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
public sealed class MapBoard
{
    /// <summary>How strongly a controller's color tints a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The strength that the map proof settled on.</para>
    /// <para>When to use: By <see cref="LookOf"/>.</para>
    /// <para>Expected outcome: 0.32.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double TintStrength = 0.32;

    /// <summary>The map the board lies on.</summary>
    private readonly GameMap _map;

    /// <summary>The controller of each known hex.</summary>
    private readonly FrozenDictionary<HexCell, Owner> _controllers;

    /// <summary>The hexes that the viewer sees now.</summary>
    private readonly FrozenSet<HexCell> _visible;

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
        _visible = view.HexSightings.Where(sighting => sighting.IsVisible).Select(sighting => sighting.Cell).ToFrozenSet();
        _explored = view.HexSightings.Select(sighting => sighting.Cell).ToFrozenSet();
        Piles = piles;
        _pileByCell = piles.ToFrozenDictionary(pile => pile.Cell);
        Marks = MarksFor(map, view);
        LastSeen = viewer is null ? [] : LastSeenFor(view, piles, _visible);
    }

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
    /// <para>When to use: When drawing city, airport, seaport, rubble and tick marks.</para>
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
    public static MapBoard Create(GameMap map, MatchView view, SeatId? viewer, bool observing = false)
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
            units.AddRange(view.Own.Units.Select(unit => new BoardUnit(unit.Id, owner, unit.Cell, unit.DisplayOrder) { OriginCode = unit.OriginCode, IsMercenary = unit.IsMercenary, Carrier = unit.Carrier }));
        }

        units.AddRange(view.OtherUnits.Select(unit => new BoardUnit(unit.Id, unit.Owner, unit.Cell, unit.DisplayOrder) { OriginCode = unit.OriginCode }));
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

    /// <summary>Tells whether the viewer has explored a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Airport and seaport glyphs show only on hexes that the seat has explored. With fog off, or for every side, every hex counts as explored.</para>
    /// <para>When to use: When choosing which hexes get glyphs.</para>
    /// <para>Expected outcome: True for an explored hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool IsExplored(HexCell cell) => !_fog || _explored.Contains(cell);

    /// <summary>Tells whether a hex is drawn fogged.</summary>
    /// <remarks>
    /// <para>Purpose: Fog is grayed and darkened, and units there are not current.</para>
    /// <para>When to use: When coloring a hex or deciding whether an order may start there.</para>
    /// <para>Expected outcome: True when fog is on and the viewer does not see the hex now. Always false for every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool IsFogged(HexCell cell) => _fog && !_visible.Contains(cell);

    /// <summary>Gives how a hex is drawn on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Joins terrain color, controller tint, fog and selection into one look.</para>
    /// <para>When to use: For every hex when a view arrives, and when the selected hex changes.</para>
    /// <para>Expected outcome: The terrain's color, the controller's map color at <see cref="TintStrength"/> when a seat controls the hex, whether the hex is fogged, and whether it is selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="selected">Whether it is the selected hex.</param>
    public CellLook LookOf(HexCell cell, bool selected)
    {
        RgbColor ground = _map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? TerrainPalette.ColorOf(hex.Terrain) : TerrainPalette.OffMap;
        bool held = _controllers.TryGetValue(cell, out Owner controller) && controller.Seat is not null;
        return new CellLook(ground, held ? SeatPalettes.Of(controller).Map : default, held ? TintStrength : 0.0, IsFogged(cell), selected);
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
    private static ImmutableArray<HexMarks> MarksFor(GameMap map, MatchView view)
    {
        Dictionary<HexCell, HexInfrastructure> damaged = view.Damage.ToDictionary(damage => damage.Cell, damage => damage.Infrastructure);
        Dictionary<HexCell, int> fortified = view.Fortifications.ToDictionary(item => item.Cell, item => item.Count);
        Dictionary<HexCell, Owner> controllers = view.Controllers.ToDictionary(control => control.Cell, control => control.Owner);
        ImmutableArray<HexMarks>.Builder marks = ImmutableArray.CreateBuilder<HexMarks>();
        foreach (StrategicHex hex in map.Hexes.Values)
        {
            HexInfrastructure start = hex.Infrastructure;
            int count = fortified.GetValueOrDefault(hex.Cell);
            if (start.UrbanCells == 0 && start.Airports == 0 && start.Seaports == 0 && count == 0)
            {
                continue;
            }

            marks.Add(new HexMarks(hex.Cell, start, damaged.GetValueOrDefault(hex.Cell, start), count, FortificationTicks.PerEdge(count, start.UrbanCells), controllers.GetValueOrDefault(hex.Cell)));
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
                .Select(group => new LastSeenGroup(group.Key, [.. group.OrderBy(sighting => sighting.Unit)])),
        ];
    }
}
