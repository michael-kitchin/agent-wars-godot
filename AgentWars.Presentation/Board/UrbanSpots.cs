using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The places where an urban block can stand in each hex of a match map.</summary>
/// <remarks>
/// <para>Purpose: A hex's urban cells are tactical cells inside it, so the blocks of a match stand on them. A block stands on every standing urban cell of an explored hex, never on a cell that has a city name (its disk stands there), an airport or a seaport, or inside the coin's free circle, and no more than 24 stand in a hex. The cities that a hex has lost are the first urban cells in cell order that are neither an airport nor a seaport, named or not, which is the rubble rule of <see cref="InfraMarks"/>, so a block never stands where rubble lies. The list is prepared once because about 343 tactical cells of each hex would otherwise be read on every turn.</para>
/// <para>When to use: Prepare it once on the loading worker, and ask <see cref="Standing"/> for each explored hex of each view.</para>
/// <para>Expected outcome: Equal results when prepared twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UrbanSpots
{
    /// <summary>The most blocks that stand in one hex.</summary>
    public const int MostPerHex = 24;

    /// <summary>The urban cells of each hex in cell order, without airports and seaports, each with its level and its block's spot or null.</summary>
    private readonly Dictionary<HexCell, ImmutableArray<UrbanCell>> _cells;

    /// <summary>Makes the list.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the prepared cells.</para>
    /// <para>When to use: By <see cref="Prepare"/>.</para>
    /// <para>Expected outcome: A list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells of each hex.</param>
    private UrbanSpots(Dictionary<HexCell, ImmutableArray<UrbanCell>> cells) => _cells = cells;

    /// <summary>Reads the urban cells of every hex that has any.</summary>
    /// <remarks>
    /// <para>Purpose: The one slow step, done once on the loading worker. An airport or seaport cell is left out of the list and not kept as an empty spot, because it does not count toward rubble. The spot is null for a cell that gets no block for another reason: a city name, the coin's free circle, water, or a water terrain.</para>
    /// <para>When to use: Once for a match map.</para>
    /// <para>Expected outcome: Hexes without urban cells are not in the list.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or surface.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="surface">The surface, which places and checks the water.</param>
    public static UrbanSpots Prepare(GameMap map, MapSurface surface)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(surface);
        var cells = new Dictionary<HexCell, ImmutableArray<UrbanCell>>();
        double free = HintPlacement.FreeRadius;
        IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfUrban(map);
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            WorldPoint coin = surface.Frame.WorldAt(HexGrid.Center(hex.Cell));
            ImmutableArray<UrbanCell>.Builder list = ImmutableArray.CreateBuilder<UrbanCell>();
            foreach (HexCell cell in map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Order())
            {
                if (!map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) || !tactical.IsUrban || tactical.IsAirport || tactical.IsSeaport)
                {
                    continue;
                }

                HintLevel level = levels[cell];
                HintSpot? spot = tactical.Terrain == TerrainKind.Water ? null : Spot(surface, cell, map.CityNames.ContainsKey(cell), coin, free);
                list.Add(new UrbanCell(cell, level, spot is null ? null : Block(spot, cell, level)));
            }

            if (list.Count > 0)
            {
                cells[hex.Cell] = list.ToImmutable();
            }
        }

        return new UrbanSpots(cells);
    }

    /// <summary>Gives a spot the height and width of a block of its level.</summary>
    /// <remarks>
    /// <para>Purpose: A block's height is in its band (<see cref="UrbanHeights"/>), spread by the cell's hash, and its width follows its level.</para>
    /// <para>When to use: When the blocks are prepared.</para>
    /// <para>Expected outcome: The spot with its scale as the height in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="spot">The placed spot.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="level">The cell's level.</param>
    private static HintSpot Block(HintSpot spot, HexCell cell, HintLevel level) =>
        spot with { Scale = UrbanHeights.Block(level, HintPlacement.Unit($"{cell}:{HintKind.Block}", 0, 3), UrbanHeights.WorldTop), Width = HintKinds.StepOf(HintKind.Block, level).WidthShare };

    /// <summary>Makes the heap that lies where a block stood.</summary>
    /// <remarks>
    /// <para>Purpose: A heap keeps its own size from the hash, not the block's banded height, with the mild step of its cell's level, and lies where and as wide as the block did.</para>
    /// <para>When to use: For each lost cell that has a spot.</para>
    /// <para>Expected outcome: The heap's spot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="block">The block's spot.</param>
    /// <param name="entry">The lost cell.</param>
    private static HintSpot Heap(HintSpot block, UrbanCell entry)
    {
        (double low, double high) = HintKinds.SizeOf(HintKind.Rubble);
        return block with
        {
            Scale = low + (HintPlacement.Unit($"{entry.Cell}:{HintKind.Block}", 0, 3) * (high - low)),
            Height = HintKinds.StepOf(HintKind.Rubble, entry.Level).HeightShare,
        };
    }

    /// <summary>Places the block of one urban cell.</summary>
    /// <remarks>
    /// <para>Purpose: The rule that the world map and a battle share: a named cell has a disk and no block, and a block never stands under a coin.</para>
    /// <para>When to use: When preparing the blocks of a hex, or of a battle's cells.</para>
    /// <para>Expected outcome: The spot, or null when the cell is named, on water or at the pole, or when the spot lies within <paramref name="free"/> of the coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface that the blocks stand on.</param>
    /// <param name="cell">The urban cell.</param>
    /// <param name="named">Whether the cell has a name.</param>
    /// <param name="coin">Where a coin stands that the block must stay clear of, or null.</param>
    /// <param name="free">How far the block must stay from the coin.</param>
    public static HintSpot? Spot(MapSurface surface, HexCell cell, bool named, WorldPoint? coin, double free)
    {
        HintSpot? spot = named ? null : HintPlacement.ForCell(surface, cell);
        return spot is not null && coin is { } at && Math.Sqrt(Math.Pow(spot.Point.X - at.X, 2) + Math.Pow(spot.Point.Z - at.Z, 2)) < free ? null : spot;
    }

    /// <summary>Tells whether a hex has any urban cells to show.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the changes skip every other hex.</para>
    /// <para>When to use: By the bookkeeping of the blocks.</para>
    /// <para>Expected outcome: True for a hex with urban cells that are not airports or seaports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex.</param>
    public bool Has(HexCell hex) => _cells.ContainsKey(hex);

    /// <summary>Gives the blocks that stand in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Skips the first <paramref name="lost"/> urban cells, which lie in rubble, and takes the first 24 spots that are not null.</para>
    /// <para>When to use: For each explored hex of each view.</para>
    /// <para>Expected outcome: At most <see cref="MostPerHex"/> spots, empty for a hex that is not in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Standing(HexCell hex, int lost) =>
        _cells.TryGetValue(hex, out ImmutableArray<UrbanCell> list)
            ? [.. list.Skip(Math.Max(0, lost)).Select(entry => entry.Spot).OfType<HintSpot>().Take(MostPerHex)]
            : [];

    /// <summary>Gives the pieces of rubble that lie in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Takes exactly the first <paramref name="lost"/> entries of the hex's list, null spots included, where <see cref="Standing"/> skips them, so the two split the one list at the same place, and then drops the entries that get no spot.</para>
    /// <para>When to use: For each explored hex of each view, beside <see cref="Standing"/>.</para>
    /// <para>Expected outcome: At most <see cref="MostPerHex"/> spots, none for no loss, and never a spot that <see cref="Standing"/> gives. Each lies where its cell's block stood, as wide as it, with a heap's own height and the step of the cell's level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Fallen(HexCell hex, int lost) =>
        [.. LostEntries(hex, lost).Where(entry => entry.Spot is not null).Take(MostPerHex).Select(entry => Heap(entry.Spot!, entry))];

    /// <summary>Gives the cells that carry a piece of rubble in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A rubble disk is left out only on the cells where a piece lies, so the cells that <see cref="Fallen"/> turns into spots are named here.</para>
    /// <para>When to use: For each explored hex, with the same <paramref name="lost"/> as <see cref="Fallen"/>.</para>
    /// <para>Expected outcome: One cell for each spot of <see cref="Fallen"/>, in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HexCell> FallenCells(HexCell hex, int lost) => [.. LostEntries(hex, lost).Where(entry => entry.Spot is not null).Take(MostPerHex).Select(entry => entry.Cell)];

    /// <summary>Gives the first entries of a hex's list, the cells that lost their city.</summary>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    private IEnumerable<UrbanCell> LostEntries(HexCell hex, int lost) =>
        _cells.TryGetValue(hex, out ImmutableArray<UrbanCell> list) ? list.Take(Math.Max(0, lost)) : [];

    /// <summary>One urban cell of a hex.</summary>
    /// <param name="Cell">The cell.</param>
    /// <param name="Level">The cell's level, from the map's start data.</param>
    /// <param name="Spot">The block's spot, or null when the cell takes none.</param>
    private readonly record struct UrbanCell(HexCell Cell, HintLevel Level, HintSpot? Spot);
}
