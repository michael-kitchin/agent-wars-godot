using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The places where an urban block can stand in each hex of a match map, each chosen by <see cref="UrbanSlots"/>.</summary>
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
    /// <para>Purpose: The one slow step, done once on the loading worker. An airport or seaport cell is left out of the list and not kept as an empty spot, because it does not count toward rubble. The spot is null for a cell that gets no block for another reason: a city name, water terrain, or no place that is on land, clear of the coin and clear of the other blocks. Every block's place is chosen here, over the whole map at once (<see cref="UrbanSlots"/>), so a block never moves when a neighbor falls.</para>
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
        SurfaceFrame frame = surface.Frame;
        IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfUrban(map);
        var listed = new List<(HexCell Hex, ImmutableArray<(HexCell Cell, HintLevel Level)> Cells)>();
        var sites = new List<SlotSite>();
        var coins = new Dictionary<HexCell, WorldPoint>();
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            ImmutableArray<(HexCell Cell, HintLevel Level)>.Builder cells = ImmutableArray.CreateBuilder<(HexCell Cell, HintLevel Level)>();
            coins[hex.Cell] = frame.WorldAt(HexGrid.Center(hex.Cell));
            foreach (HexCell cell in map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Order())
            {
                if (!map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) || !tactical.IsUrban || tactical.IsAirport || tactical.IsSeaport)
                {
                    continue;
                }

                HintLevel level = levels[cell];
                cells.Add((cell, level));
                if (tactical.Terrain != TerrainKind.Water && !map.CityNames.ContainsKey(cell) && Math.Abs(HexGrid.Center(cell).Latitude) < frame.Projection.MaxAbsLatitude - 0.01)
                {
                    sites.Add(UrbanSlots.SiteOf(frame, cell, hex.Cell, HintKinds.BlockWidth * HintKinds.StepOf(HintKind.Block, level).WidthShare));
                }
            }

            if (cells.Count > 0)
            {
                listed.Add((hex.Cell, cells.ToImmutable()));
            }
        }

        ImmutableDictionary<HexCell, SlotSquare> squares = UrbanSlots.Choose(sites, (site, square) => Stands(surface, coins[site.Hex], site.Cell, square), frame.Wraps ? frame.WorldWidth : 0.0);
        return new UrbanSpots(listed.ToDictionary(item => item.Hex, item => item.Cells.Select(entry => new UrbanCell(entry.Cell, entry.Level, squares.TryGetValue(entry.Cell, out SlotSquare square) ? Block(square, entry.Cell, entry.Level) : null)).ToImmutableArray()));
    }

    /// <summary>Says whether a block, and the heap that would replace it, may stand on a square.</summary>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="coin">The coin of the cell's hex.</param>
    /// <param name="cell">The cell, whose hash turns its heap.</param>
    /// <param name="square">The square.</param>
    /// <returns>True when it is clear of the coin, the block is dry at its turn and the heap at the heap's own.</returns>
    private static bool Stands(MapSurface surface, WorldPoint coin, HexCell cell, SlotSquare square) =>
        Math.Sqrt(Math.Pow(square.Center.X - coin.X, 2) + Math.Pow(square.Center.Z - coin.Z, 2)) >= HintPlacement.FreeRadius
        && HintPlacement.IsDry(surface, square.Center, square.Yaw, square.Side, HintKind.Block)
        && HintPlacement.IsDry(surface, square.Center, HeapYaw(cell), square.Side, HintKind.Rubble);

    /// <summary>Gives the turn of a cell's heap, which keeps its own and not the city's.</summary>
    /// <param name="cell">The cell.</param>
    private static double HeapYaw(HexCell cell) => HintPlacement.Unit($"{cell}:{HintKind.Block}", 0, 2) * 2.0 * Math.PI;

    /// <summary>Makes the block of a chosen square, with the height of its level and the shade of its cell.</summary>
    /// <remarks>
    /// <para>Purpose: A block's height is in its band (<see cref="UrbanHeights"/>), spread by the cell's hash, and its width is the square's, which is narrowed where cells are close.</para>
    /// <para>When to use: When the blocks are prepared.</para>
    /// <para>Expected outcome: The spot with its scale as the height in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="square">The chosen square.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="level">The cell's level.</param>
    private static HintSpot Block(SlotSquare square, HexCell cell, HintLevel level)
    {
        string text = $"{cell}:{HintKind.Block}";
        var block = new HintSpot(square.Center, square.Yaw, UrbanHeights.Block(level, HintPlacement.Unit(text, 0, 3), UrbanHeights.WorldTop), ((2.0 * HintPlacement.Unit(text, 0, 4)) - 1.0) * 0.08)
        {
            Width = square.Side / HintKinds.BlockWidth,
            Variant = level == HintLevel.High ? HintMeshData.SteppedVariant : 0,
        };
        return UrbanFootprint.Apply(block, cell);
    }

    /// <summary>Makes the heap that lies where a block stood.</summary>
    /// <remarks>
    /// <para>Purpose: A heap keeps its own size from the hash, not the block's banded height, with the mild step of its cell's level, lies where and as wide as the block did, at a turn of its own, and takes a shape and squash of its cell (<see cref="HintPlacement.ShapeHeap"/>).</para>
    /// <para>When to use: For each lost cell that has a spot.</para>
    /// <para>Expected outcome: The heap's spot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="block">The block's spot.</param>
    /// <param name="entry">The lost cell.</param>
    private static HintSpot Heap(HintSpot block, UrbanCell entry)
    {
        (double low, double high) = HintKinds.SizeOf(HintKind.Rubble);
        HintSpot heap = block with
        {
            Yaw = HeapYaw(entry.Cell),
            StretchX = 1.0,
            StretchZ = 1.0,
            Scale = low + (HintPlacement.Unit($"{entry.Cell}:{HintKind.Block}", 0, 3) * (high - low)),
            Height = HintKinds.StepOf(HintKind.Rubble, entry.Level).HeightShare,
        };
        return HintPlacement.ShapeHeap(heap, entry.Cell, 0);
    }

    /// <summary>Places the block of one urban cell of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A named cell has a disk and no block, and a block never stands under a coin. The world map chooses its places with <see cref="UrbanSlots"/>.</para>
    /// <para>When to use: When preparing the blocks of a battle's cells.</para>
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

    /// <summary>Gives the clearance lights of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Up to <see cref="CityLightLook.MostPerHex"/> of the tallest standing high blocks carry a light, with ties broken by a hash of the cell. A lost block leaves the pick and the next tallest takes its place.</para>
    /// <para>When to use: For each explored hex of each view, with the same <paramref name="lost"/> as <see cref="Standing"/>.</para>
    /// <para>Expected outcome: No light for a hex without a high block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<CityLight> Lights(HexCell hex, int lost) =>
        _cells.TryGetValue(hex, out ImmutableArray<UrbanCell> list)
            ?
            [
                .. list.Skip(Math.Max(0, lost))
                    .Where(entry => entry.Spot is not null)
                    .Take(MostPerHex)
                    .Where(entry => entry.Level == HintLevel.High)
                    .OrderByDescending(entry => entry.Spot!.Scale * entry.Spot.Height)
                    .ThenBy(entry => HintPlacement.Unit($"{entry.Cell}:light", 0, 0))
                    .Take(CityLightLook.MostPerHex)
                    .Select(entry => CityLightLook.On(entry.Cell, $"{entry.Cell}:light", entry.Spot!)),
            ]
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
