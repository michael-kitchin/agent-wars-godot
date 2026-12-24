using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Start;

/// <summary>The map, match and battle facts that the placement of a battle works from.</summary>
/// <remarks>
/// <para>Purpose: Keeps the long argument lists of the placement functions short.</para>
/// <para>When to use: By <see cref="BattleStart"/> only.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record PlacementInput
{
    /// <summary>The loaded map of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the map with the other facts of one battle's placement.</para>
    /// <para>When to use: Set by <see cref="BattleStart.Place"/> when it calls the placement loop. Passed along to the placement loop with the other facts; no placement step reads it at present.</para>
    /// <para>Expected outcome: The map that the battle's hex belongs to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required GameMap Map { get; init; }

    /// <summary>The match state at the moment the battle is placed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the placement which side controls the battle's hex, which makes it the defender, and which hex each parent came from.</para>
    /// <para>When to use: Set by <see cref="BattleStart.Place"/> when it calls the placement loop; read by the placement loop for the hex's controller and the parents' previous hexes.</para>
    /// <para>Expected outcome: The state before any sub-unit is placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchState State { get; init; }

    /// <summary>The strategic hex where the battle is fought.</summary>
    /// <remarks>
    /// <para>Purpose: Is the centre that the cell order of each parent starts from, and the hex whose controller defends.</para>
    /// <para>When to use: Set by <see cref="BattleStart.Place"/> when it calls the placement loop; read by the placement loop and by <see cref="PlacementOrder"/>.</para>
    /// <para>Expected outcome: The battle's hex; a parent whose previous hex differs from it gets a cell order that starts from the side it came from.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Hex { get; init; }

    /// <summary>The id of the battle being placed.</summary>
    /// <remarks>
    /// <para>Purpose: Seeds the random order of the cells, so that each battle and each parent gets its own repeatable order.</para>
    /// <para>When to use: Set by <see cref="BattleStart.Place"/> when it calls the placement loop; read by the placement loop when it asks <see cref="PlacementOrder"/> for cells.</para>
    /// <para>Expected outcome: The new battle's id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleId Id { get; init; }

    /// <summary>The terrain facts of the core cells that the units are placed on.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which cells a unit of each type may start on and which cells raise a cell's rank in the order.</para>
    /// <para>When to use: Set by <see cref="BattleStart.Place"/> when it calls the placement loop from <see cref="PlacementGround.Of"/>; read by the placement loop and by each parent's placement.</para>
    /// <para>Expected outcome: The core, its terrain, airports, fortified cells and urban cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlacementGround Ground { get; init; }

    /// <summary>The lead and opposing parties of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two sides with the other facts of one battle's placement.</para>
    /// <para>When to use: Set by <see cref="BattleStart.Place"/> when it calls the placement loop. Passed along to the placement loop with the other facts; no placement step reads it at present.</para>
    /// <para>Expected outcome: The two owners whose units are placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleParties Parties { get; init; }

    /// <summary>The cells of the battle area.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the footprint with the other facts of one battle's placement.</para>
    /// <para>When to use: Set by <see cref="BattleStart.Place"/> when it calls the placement loop. Passed along to the placement loop with the other facts; no placement step reads it at present.</para>
    /// <para>Expected outcome: The core and the footprint of the battle; the core is already in <see cref="Ground"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleArea Area { get; init; }
}

/// <summary>A parent unit with the cells it may be placed on.</summary>
/// <remarks>
/// <para>Purpose: One parent's turn in the placement loop.</para>
/// <para>When to use: By <see cref="BattleStart"/> only.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Parent">The strategic unit.</param>
/// <param name="Count">How many sub-units it becomes.</param>
/// <param name="Ordered">The core cells in the order for this parent.</param>
/// <param name="Defender">The defending side, or null.</param>
/// <param name="DefenderFortified">The fortified cells of the defender.</param>
internal sealed record ParentPlacement(MatchUnit Parent, int Count, IReadOnlyList<HexCell> Ordered, Owner? Defender, IReadOnlyList<HexCell> DefenderFortified);

/// <summary>The terrain facts of the core cells at the opening of a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's placement terrain: the override kinds of the core cells, their urban, rubble and seaport flags, their airports, their road and railway sides and the fortified cells of the footprint. A cell with no override takes the kind of the battle's hex.</para>
/// <para>When to use: By <see cref="BattleStart"/> only.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PlacementGround
{
    /// <summary>The set of core cells that a naval unit may move among.</summary>
    /// <remarks>
    /// <para>Purpose: The footprint of the placement checks.</para>
    /// <para>When to use: By <see cref="Allows"/>.</para>
    /// <para>Expected outcome: The core.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MarchSet _coreMarch;

    /// <summary>Initializes the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the parts that <see cref="Of"/> reads.</para>
    /// <para>When to use: By <see cref="Of"/> only.</para>
    /// <para>Expected outcome: A new ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="core">The core cells.</param>
    /// <param name="terrain">The terrain of the core.</param>
    /// <param name="airports">The airports of the core.</param>
    /// <param name="fortificationOwners">The owner of each fortified cell of the footprint.</param>
    /// <param name="urbanForOrder">The cells whose raw urban flag is set.</param>
    private PlacementGround(ImmutableArray<HexCell> core, TacticalTerrain terrain, ImmutableSortedSet<HexCell> airports, ImmutableSortedDictionary<HexCell, Owner> fortificationOwners, IReadOnlySet<HexCell> urbanForOrder)
    {
        Core = core;
        CoreSet = [.. core];
        Terrain = terrain;
        Airports = airports;
        FortificationOwners = fortificationOwners;
        UrbanForOrder = urbanForOrder;
        _coreMarch = new MarchSet(core);
    }

    /// <summary>Gets the core cells in the order of the area.</summary>
    /// <remarks>
    /// <para>Purpose: The cells that sub-units start on.</para>
    /// <para>When to use: By the placement.</para>
    /// <para>Expected outcome: The core.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Core { get; }

    /// <summary>Gets the core cells as a set.</summary>
    /// <remarks>
    /// <para>Purpose: Fast membership tests.</para>
    /// <para>When to use: By the placement.</para>
    /// <para>Expected outcome: The core.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HashSet<HexCell> CoreSet { get; }

    /// <summary>Gets the terrain of the core cells.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain that the movement rules read when they decide whether a unit may stand on a cell.</para>
    /// <para>When to use: By the placement.</para>
    /// <para>Expected outcome: Kinds from override rows only, with the hex's kind for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TacticalTerrain Terrain { get; }

    /// <summary>Gets the airports of the core.</summary>
    /// <remarks>
    /// <para>Purpose: Air units start on airports only.</para>
    /// <para>When to use: By the placement and the frozen battle.</para>
    /// <para>Expected outcome: The airport cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<HexCell> Airports { get; }

    /// <summary>Gets the owner of each fortified cell of the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps other sides off the fortified cells.</para>
    /// <para>When to use: By the placement and the frozen battle.</para>
    /// <para>Expected outcome: The owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, Owner> FortificationOwners { get; }

    /// <summary>Gets the core cells that are urban, before rubble is taken out.</summary>
    /// <remarks>
    /// <para>Purpose: The urban cells that raise a cell's score in the order of the cells.</para>
    /// <para>When to use: By <see cref="PlacementOrder"/>.</para>
    /// <para>Expected outcome: The cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<HexCell> UrbanForOrder { get; }

    /// <summary>Reads the ground of a battle's core.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the override kinds and the flags of the core cells.</para>
    /// <para>When to use: When a battle is placed.</para>
    /// <para>Expected outcome: The ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="area">The area of the battle.</param>
    /// <param name="enclosingKind">The kind of the battle's hex.</param>
    public static PlacementGround Of(GameMap map, MatchState state, BattleArea area, TerrainKind enclosingKind)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(area);
        ImmutableArray<HexCell> core = area.Core;
        Dictionary<HexCell, TerrainKind> kinds = TerrainOverrides.ForCells(map, core).ToDictionary(row => row.Cell, row => row.Kind);
        TacticalFeatures[] features = [.. core.Select(cell => CellFeatures.Now(map, state, cell))];
        ImmutableSortedSet<HexCell> seaports = [.. core.Where((cell, index) => features[index].IsSeaport)];
        ImmutableSortedSet<HexCell> airports = [.. core.Where((cell, index) => features[index].IsAirport)];
        HashSet<HexCell> coreSet = [.. core];
        var terrain = new TacticalTerrain(kinds, enclosingKind, new TerrainFlags(UrbanOf(map, state, core), RubbleOf(state, core), seaports), TacticalTerrain.LinesOf(map, coreSet));
        return new PlacementGround(core, terrain, airports, FortificationPlacement.Owners(map, state, area.Cells), new HashSet<HexCell>(core.Where((cell, index) => features[index].IsUrban)));
    }

    /// <summary>Gives the urban cells of a list, without the cells that are rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The urban half of the reference's <c>tacticalUrbanRubbleFlagRecordsForFootprint</c>.</para>
    /// <para>When to use: For the core and for the whole footprint.</para>
    /// <para>Expected outcome: The urban cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="cells">The cells.</param>
    public static ImmutableSortedSet<HexCell> UrbanOf(GameMap map, MatchState state, IEnumerable<HexCell> cells) =>
        [.. cells.Where(cell => !state.Rubble.ContainsKey(cell) && CellFeatures.Now(map, state, cell).IsUrban)];

    /// <summary>Gives the rubble cells of a list.</summary>
    /// <remarks>
    /// <para>Purpose: The rubble half of the reference's <c>tacticalUrbanRubbleFlagRecordsForFootprint</c>.</para>
    /// <para>When to use: For the core and for the whole footprint.</para>
    /// <para>Expected outcome: The cells that a strike destroyed features in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="cells">The cells.</param>
    public static ImmutableSortedSet<HexCell> RubbleOf(MatchState state, IEnumerable<HexCell> cells) =>
        [.. cells.Where(cell => state.Rubble.ContainsKey(cell))];

    /// <summary>Tells whether a unit of a type may be placed on a core cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isTacticalCellPassableForUnitType</c>. A ship needs navigable water with a neighbor it can move to, an air unit an airport, and a land unit a cell it may stand on without transport or a road or railway into the core. Anything else may stand anywhere but water.</para>
    /// <para>When to use: For each candidate cell.</para>
    /// <para>Expected outcome: True when the unit may be placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="cell">The cell.</param>
    public bool Allows(UnitType type, HexCell cell) => type switch
    {
        UnitType.Naval => EnterCosts.NavalNavigable(Terrain, cell) && MarchPlanner.NavalHasMovableNeighbor(cell, _coreMarch, Terrain),
        UnitType.Air => Airports.Contains(cell),
        UnitType.Infantry or UnitType.Armor => EnterCosts.MayOccupyWithoutTransport(type, cell, Terrain)
            || (Terrain.Lines.Count > 0 && RoadRailLinks.SpawnAllowedViaTransport(cell, CoreSet, Terrain.Lines, Terrain.Flags.Rubble)),
        _ => Terrain.KindAt(cell) != TerrainKind.Water,
    };
}
