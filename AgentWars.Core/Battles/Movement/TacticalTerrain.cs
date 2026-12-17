using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The terrain of a battle's cells as the march rules read it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalTerrainKindResolver</c> built by <c>buildTacticalTerrainKindResolverFromSnapshot</c>: the kind, urban, rubble and seaport flags of each cell, and the road and railway masks. A cell with no kind of its own has the kind of the enclosing hex.</para>
/// <para>When to use: By every march check, cost and search of a battle. Build it once for a battle and share it.</para>
/// <para>Expected outcome: An immutable view. The reference's second road path, a hook that a test could supply by hand, is not ported because no snapshot ever sets it without the masks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TacticalTerrain
{
    /// <summary>The kind of each cell that has its own.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTerrainKindByH3</c>.</para>
    /// <para>When to use: By <see cref="KindAt"/> only.</para>
    /// <para>Expected outcome: The frozen kinds of the battle's cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly IReadOnlyDictionary<HexCell, TerrainKind> _kinds;

    /// <summary>The kind of a cell that has none of its own.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>strategicHexTerrainKind</c>.</para>
    /// <para>When to use: By <see cref="KindAt"/> only.</para>
    /// <para>Expected outcome: The terrain of the enclosing hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TerrainKind _parentKind;

    /// <summary>Creates the terrain of a battle from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the battle and the tests build the same view.</para>
    /// <para>When to use: Through <see cref="Of"/> for a real battle, directly in tests.</para>
    /// <para>Expected outcome: A view that holds the given collections.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each cell that has its own.</param>
    /// <param name="parentKind">The kind of a cell that has none.</param>
    /// <param name="flags">The urban, rubble and seaport cells.</param>
    /// <param name="lines">The road and railway masks of the cells that have any.</param>
    public TacticalTerrain(IReadOnlyDictionary<HexCell, TerrainKind> kinds, TerrainKind parentKind, TerrainFlags flags, IReadOnlyDictionary<HexCell, TransportMasks> lines)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(flags);
        ArgumentNullException.ThrowIfNull(lines);
        _kinds = kinds;
        _parentKind = parentKind;
        Flags = flags;
        Lines = lines;
    }

    /// <summary>The text that tells two terrains apart, built when first asked.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Signature"/>.</para>
    /// <para>When to use: By <see cref="Signature"/> only.</para>
    /// <para>Expected outcome: Null until built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string? _signature;

    /// <summary>Gets the urban, rubble and seaport cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalIsUrbanByH3</c>, <c>tacticalIsRubbleByH3</c> and <c>tacticalIsSeaportByH3</c>.</para>
    /// <para>When to use: By the cost and block checks.</para>
    /// <para>Expected outcome: Three sets of cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TerrainFlags Flags { get; }

    /// <summary>Gets the road and railway masks of the cells that have any.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>roadRailByH3</c>. When it is empty the battle has no line, and every step takes the open-ground price.</para>
    /// <para>When to use: By the line checks.</para>
    /// <para>Expected outcome: Masks by cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<HexCell, TransportMasks> Lines { get; }

    /// <summary>Gets whether the battle has any road or railway mask.</summary>
    /// <remarks>
    /// <para>Purpose: The reference sets its line context only when the map of masks is not empty.</para>
    /// <para>When to use: By the land march cost.</para>
    /// <para>Expected outcome: True when <see cref="Lines"/> holds a cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasLines => Lines.Count > 0;

    /// <summary>Gets a text that differs whenever any kind, flag or line of the terrain differs.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTerrainLayerSignature</c>. The march plan cache uses it to drop plans made on other terrain, for example after a cell turned to rubble.</para>
    /// <para>When to use: By the march plan cache.</para>
    /// <para>Expected outcome: The enclosing kind, the cell kinds, the seaport, urban and rubble cells and the side flags of each line cell, each in cell order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Signature => _signature ??= BuildSignature();

    /// <summary>Builds the terrain of a battle from the map.</summary>
    /// <remarks>
    /// <para>Purpose: Derives the cells, the road and railway masks and the enclosing hex's kind from the map, because a battle does not store them.</para>
    /// <para>When to use: When a battle's marches are checked or planned.</para>
    /// <para>Expected outcome: The terrain with the battle's frozen kinds, flags and the masks of its footprint.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the battle's hex is not on the map.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="battle">The battle.</param>
    public static TacticalTerrain Of(GameMap map, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Trace("Reading the terrain of battle {0}", battle.Id);
        if (!map.Hexes.TryGetValue(battle.Hex, out StrategicHex? enclosing))
        {
            throw new InvalidOperationException($"The battle's hex {battle.Hex} is not on the map.");
        }

        HashSet<HexCell> footprint = [.. BattleArea.For(map, battle.Hex).Cells];
        return new TacticalTerrain(battle.TerrainKinds, enclosing.Terrain, new TerrainFlags(battle.Urban, battle.Rubble, battle.Seaports), LinesOf(map, footprint));
    }

    /// <summary>Reads the road and railway sides of the cells of a footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalFootprintTransportOverlayRecords</c>: both sides lists of a cell are padded to one length, and cells without a line are left out.</para>
    /// <para>When to use: When the terrain of a battle, or of its opening cells, is built.</para>
    /// <para>Expected outcome: The lines of the cells that have any.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="footprint">The cells to read.</param>
    public static Dictionary<HexCell, TransportMasks> LinesOf(GameMap map, IReadOnlySet<HexCell> footprint)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(footprint);
        IEnumerable<(HexCell, ImmutableArray<bool>, ImmutableArray<bool>)> overlays = footprint
            .Where(cell => map.RoadSides.ContainsKey(cell) || map.RailSides.ContainsKey(cell))
            .Select(cell => (cell, SidesOf(map.RoadSides, cell, map.RailSides), SidesOf(map.RailSides, cell, map.RoadSides)));
        return RoadRailLinks.FootprintMasks(footprint, overlays);
    }

    /// <summary>Gives the kind of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>effectiveKindForTacticalHex</c>.</para>
    /// <para>When to use: Wherever a cost or a block depends on the ground.</para>
    /// <para>Expected outcome: The cell's own kind, or the enclosing hex's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public TerrainKind KindAt(HexCell cell) => _kinds.TryGetValue(cell, out TerrainKind kind) ? kind : _parentKind;

    /// <summary>Gives the movement category of a cell's ground.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>normalizeDbTerrainKindToTacticalCategory</c> applied to the cell's kind.</para>
    /// <para>When to use: When a land enter cost is read.</para>
    /// <para>Expected outcome: One of the eight categories.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public TacticalMovementCategory CategoryAt(HexCell cell) => CategoryOf(KindAt(cell));

    /// <summary>Gives the movement category of a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>normalizeDbTerrainKindToTacticalCategory</c> for the port's typed kinds.</para>
    /// <para>When to use: When a category is needed for a kind that is not a cell's, such as a unit's birth terrain.</para>
    /// <para>Expected outcome: Forest gives forests, mountain gives mountains, wetlands gives wetlands, and plains, desert, arctic, coastal and water give their own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static TacticalMovementCategory CategoryOf(TerrainKind kind) => TerrainCategories.FromTerrainKind(TerrainKindNames.Of(kind), null);

    /// <summary>Builds the signature text.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the terrain in a fixed order, so two equal terrains give the same text.</para>
    /// <para>When to use: By <see cref="Signature"/> only.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string BuildSignature()
    {
        string Join(IEnumerable<string> parts) => string.Join(';', parts);
        string Cells(IEnumerable<HexCell> cells) => Join(cells.OrderBy(cell => cell).Select(cell => cell.ToString()));
        string kinds = Join(_kinds.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{TerrainKindNames.Of(pair.Value)}"));
        string lines = Join(Lines.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{string.Concat(pair.Value.Road.Zip(pair.Value.Rail, (road, rail) => (road ? "1" : "0") + (rail ? "1" : "0")))}"));
        return $"{TerrainKindNames.Of(_parentKind)}|{kinds}|sp:{Cells(Flags.Seaports)}|u:{Cells(Flags.Urban)}|rb:{Cells(Flags.Rubble)}|tr:{lines}";
    }

    /// <summary>Reads a side list of one cell, or empty sides of the same length when the cell has none in that list.</summary>
    /// <remarks>
    /// <para>Purpose: The reference pads a missing list with false of the other list's length.</para>
    /// <para>When to use: By <see cref="Of"/> only.</para>
    /// <para>Expected outcome: The flags of the cell in the wanted list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The list to read.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="other">The other list, which gives the length when the cell is missing from the wanted one.</param>
    private static ImmutableArray<bool> SidesOf(FrozenDictionary<HexCell, RoadRailSides> wanted, HexCell cell, FrozenDictionary<HexCell, RoadRailSides> other) =>
        wanted.TryGetValue(cell, out RoadRailSides? sides) ? sides.Flags : [.. other[cell].Flags.Select(_ => false)];
}

/// <summary>The cells of a battle that are urban, rubble or seaports.</summary>
/// <remarks>
/// <para>Purpose: Keeps the three flag sets of the battle together for the terrain checks.</para>
/// <para>When to use: When a <see cref="TacticalTerrain"/> is built.</para>
/// <para>Expected outcome: Three sets, never null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Urban">The urban cells that are not rubble.</param>
/// <param name="Rubble">The rubble cells.</param>
/// <param name="Seaports">The seaport cells.</param>
public sealed record TerrainFlags(IReadOnlySet<HexCell> Urban, IReadOnlySet<HexCell> Rubble, IReadOnlySet<HexCell> Seaports)
{
    /// <summary>Gets flags with no cell set.</summary>
    /// <remarks>
    /// <para>Purpose: A starting point for a battle without infrastructure.</para>
    /// <para>When to use: In tests and for a bare footprint.</para>
    /// <para>Expected outcome: Three empty sets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TerrainFlags None { get; } = new(ImmutableSortedSet<HexCell>.Empty, ImmutableSortedSet<HexCell>.Empty, ImmutableSortedSet<HexCell>.Empty);
}
