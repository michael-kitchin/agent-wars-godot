using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The places where urban blocks stand in each hex of a match map, each the middle of a square of the hex's street grid (<see cref="StreetLattice"/>).</summary>
/// <remarks>
/// <para>Purpose: A hex's urban cells are tactical cells inside it, so the blocks of a match stand on them. A block stands on every standing urban cell of an explored hex, in the first square of the cell's hashed order (<see cref="StreetLattice.SquaresIn"/>) that is clear, never on a cell that has a city name (its disk stands there), an airport or a seaport, or inside the coin's free circle, and no more than 24 cells of a hex show blocks. The cities that a hex has lost are the first urban cells in cell order that are neither an airport nor a seaport, named or not, which is the rubble rule of <see cref="InfraMarks"/>, so a block never stands where rubble lies. The list is prepared once because about 343 tactical cells of each hex would otherwise be read on every turn.</para>
/// <para>When to use: Prepare it once on the loading worker, and ask <see cref="Standing"/> for each explored hex of each view.</para>
/// <para>Expected outcome: Equal results when prepared twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UrbanSpots
{
    /// <summary>The most cells of one hex that show blocks, or heaps, which is up to twice as many blocks.</summary>
    public const int MostPerHex = 24;

    /// <summary>The urban cells of each hex in cell order, without airports and seaports, each with its level and its blocks' spots, none for a cell that takes none.</summary>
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
    /// <para>Purpose: The one slow step, done once on the loading worker. An airport or seaport cell is left out of the list and not kept as an empty spot, because it does not count toward rubble. A cell gets no block for another reason: a city name, water terrain, or no square that is on land, clear of the coin and inside its hex. Every block's place is chosen here from the cell alone, so a block never moves when a neighbor falls.</para>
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
        var cells = new Dictionary<HexCell, ImmutableArray<UrbanCell>>();
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            HexCell[] children = [.. map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Order()];
            StreetLattice? lattice = StreetLattice.For(map, frame, hex.Cell, children, StreetSizes.WorldSpacingShare);
            var ground = new HexGround(surface, hex.Cell, frame.WorldAt(HexGrid.Center(hex.Cell)), lattice);
            ImmutableArray<UrbanCell>.Builder urban = ImmutableArray.CreateBuilder<UrbanCell>();
            HashSet<HexCell> doubled = UrbanDensity.ExtraLowCells(hex.Cell, children.Where(cell => levels.TryGetValue(cell, out HintLevel found) && found == HintLevel.Low));
            foreach (HexCell cell in children)
            {
                if (!map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) || !tactical.IsUrban || tactical.IsAirport || tactical.IsSeaport)
                {
                    continue;
                }

                HintLevel level = levels[cell];
                bool open = tactical.Terrain != TerrainKind.Water && !map.CityNames.ContainsKey(cell) && Math.Abs(HexGrid.Center(cell).Latitude) < frame.Projection.MaxAbsLatitude - 0.01;
                urban.Add(new UrbanCell(cell, level, open ? Blocks(ground, cell, level, UrbanDensity.BlocksOf(level, doubled.Contains(cell))) : []));
            }

            if (urban.Count > 0)
            {
                cells[hex.Cell] = urban.ToImmutable();
            }
        }

        return new UrbanSpots(cells);
    }

    /// <summary>Stands a cell's blocks in squares of the hex's streets.</summary>
    /// <remarks>
    /// <para>Purpose: One block in each square that it takes, shrunk to <see cref="StreetSizes.BlockFit"/> of the square where its level's width is wider. The first block takes a height of the cell's level and every added one a low height (<see cref="UrbanDensity"/>).</para>
    /// <para>When to use: For each urban cell that may hold blocks.</para>
    /// <para>Expected outcome: The blocks, fewer when the cell has too few clear squares.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The hex.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="level">The cell's level.</param>
    /// <param name="count">How many blocks the cell takes.</param>
    private static ImmutableArray<HintSpot> Blocks(HexGround ground, HexCell cell, HintLevel level, int count)
    {
        if (ground.Lattice is not { } lattice)
        {
            return [];
        }

        double side = Math.Min(HintKinds.BlockWidth * HintKinds.StepOf(HintKind.Block, level).WidthShare, StreetSizes.BlockFit * lattice.Spacing);
        ImmutableArray<HintSpot>.Builder blocks = ImmutableArray.CreateBuilder<HintSpot>();
        foreach (WorldPoint square in lattice.SquaresIn(cell))
        {
            int index = blocks.Count;
            if (index == count)
            {
                break;
            }

            if (Stands(ground, cell, square, side, index))
            {
                blocks.Add(Block(new BlockPlace(square, lattice.Yaw, side), cell, index == 0 ? level : HintLevel.Low, index));
            }
        }

        return blocks.ToImmutable();
    }

    /// <summary>Says whether a block, and the heap that would replace it, may stand in a square.</summary>
    /// <param name="ground">The hex.</param>
    /// <param name="cell">The cell, whose hash turns its heap.</param>
    /// <param name="square">The square's middle.</param>
    /// <param name="side">The block's side.</param>
    /// <param name="index">The block's number in its cell.</param>
    /// <returns>True when the square is on land and clear of the coin, the heap is dry at its own turn and the block stays inside its hex.</returns>
    private static bool Stands(HexGround ground, HexCell cell, WorldPoint square, double side, int index)
    {
        StreetLattice lattice = ground.Lattice!;
        return Math.Sqrt(Math.Pow(square.X - ground.Coin.X, 2) + Math.Pow(square.Z - ground.Coin.Z, 2)) >= HintPlacement.FreeRadius
            && HintPlacement.IsDry(ground.Surface, square, lattice.Yaw, lattice.Spacing, HintKind.Block)
            && HintPlacement.IsDry(ground.Surface, square, HeapYaw(cell, index), side, HintKind.Rubble)
            && !LeavesItsHex(ground, cell, square, side);
    }

    /// <summary>Says whether a block reaches over the edge of its strategic hex, past which another hex's streets are turned another way.</summary>
    /// <remarks>
    /// <para>Purpose: Blocks in the squares of one grid never touch, and keeping each inside its hex keeps blocks of two hexes apart too.</para>
    /// <para>When to use: For each square that a block may take.</para>
    /// <para>Expected outcome: True when a corner or the middle of a side of the block lies in a cell of another hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The hex.</param>
    /// <param name="cell">The block's cell.</param>
    /// <param name="square">The block's middle.</param>
    /// <param name="side">The block's side.</param>
    private static bool LeavesItsHex(HexGround ground, HexCell cell, WorldPoint square, double side)
    {
        StreetLattice lattice = ground.Lattice!;
        (double u, double v) = lattice.GridOf(square);
        double half = side / 2.0 / lattice.Spacing;
        foreach ((double du, double dv) in (ReadOnlySpan<(double, double)>)[(-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0)])
        {
            WorldPoint edge = lattice.PointAt(u + (du * half), v + (dv * half));
            HexCell under = HexGrid.CellAt(ground.Surface.Frame.LatLngAtWorld(edge.X, edge.Z), cell.Resolution);
            if (HexGrid.Parent(under, ground.Hex.Resolution) != ground.Hex)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gives the turn of a heap, which keeps its own and not the city's.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="index">The heap's number in its cell.</param>
    private static double HeapYaw(HexCell cell, int index) => HintPlacement.Unit($"{cell}:{HintKind.Block}", index, 2) * 2.0 * Math.PI;

    /// <summary>Makes the block of a chosen square, with the height of its level and the shade of its cell.</summary>
    /// <remarks>
    /// <para>Purpose: A block's height is in its band (<see cref="UrbanHeights"/>), spread by the cell's hash, and its width is the square's, which is narrowed to fit between the streets.</para>
    /// <para>When to use: When the blocks are prepared.</para>
    /// <para>Expected outcome: The spot with its scale as the height in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">Where the block stands.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="level">The level that the block's height takes.</param>
    /// <param name="index">The block's number in its cell.</param>
    private static HintSpot Block(BlockPlace place, HexCell cell, HintLevel level, int index)
    {
        string text = $"{cell}:{HintKind.Block}";
        var block = new HintSpot(place.Center, place.Yaw, UrbanHeights.Block(level, HintPlacement.Unit(text, index, 3), UrbanHeights.WorldTop), ((2.0 * HintPlacement.Unit(text, index, 4)) - 1.0) * 0.08)
        {
            Width = place.Side / HintKinds.BlockWidth,
            Variant = level == HintLevel.High ? HintMeshData.SteppedVariant : 0,
        };
        return UrbanFootprint.Apply(block, cell, index);
    }

    /// <summary>Makes the heap that lies where a block stood.</summary>
    /// <remarks>
    /// <para>Purpose: A heap keeps its own size from the hash, not the block's banded height, with the mild step of its cell's level, lies where and as wide as the block did, at a turn of its own, and takes a shape and squash of its cell (<see cref="HintPlacement.ShapeHeap"/>).</para>
    /// <para>When to use: For each block of a lost cell.</para>
    /// <para>Expected outcome: The heap's spot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="block">The block's spot.</param>
    /// <param name="entry">The lost cell.</param>
    /// <param name="index">The block's number in its cell.</param>
    private static HintSpot Heap(HintSpot block, UrbanCell entry, int index)
    {
        (double low, double high) = HintKinds.SizeOf(HintKind.Rubble);
        HintSpot heap = block with
        {
            Yaw = HeapYaw(entry.Cell, index),
            StretchX = 1.0,
            StretchZ = 1.0,
            Scale = low + (HintPlacement.Unit($"{entry.Cell}:{HintKind.Block}", index, 3) * (high - low)),
            Height = HintKinds.StepOf(HintKind.Rubble, entry.Level).HeightShare,
        };
        return HintPlacement.ShapeHeap(heap, entry.Cell, index);
    }

    /// <summary>Places the block of one urban cell of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A named cell has a disk and no block, and a block never stands under a coin. The world map chooses its places in <see cref="Prepare"/>.</para>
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
    /// <para>Purpose: Skips the first <paramref name="lost"/> urban cells, which lie in rubble, and takes the blocks of the first 24 cells that have any, so a hex of dense cells shows up to twice that many blocks.</para>
    /// <para>When to use: For each explored hex of each view.</para>
    /// <para>Expected outcome: The blocks of at most <see cref="MostPerHex"/> cells, empty for a hex that is not in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Standing(HexCell hex, int lost) =>
        _cells.TryGetValue(hex, out ImmutableArray<UrbanCell> list)
            ? [.. Shown(list.Skip(Math.Max(0, lost))).SelectMany(entry => entry.Spots)]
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
                .. Shown(list.Skip(Math.Max(0, lost)))
                    .Where(entry => entry.Level == HintLevel.High)
                    .OrderByDescending(entry => entry.Spots[0].Scale * entry.Spots[0].Height)
                    .ThenBy(entry => HintPlacement.Unit($"{entry.Cell}:light", 0, 0))
                    .Take(CityLightLook.MostPerHex)
                    .Select(entry => CityLightLook.On(entry.Cell, $"{entry.Cell}:light", entry.Spots[0])),
            ]
            : [];

    /// <summary>Gives the pieces of rubble that lie in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Takes exactly the first <paramref name="lost"/> entries of the hex's list, cells without blocks included, so it and <see cref="Standing"/> split the one list at the same place.</para>
    /// <para>When to use: For each explored hex of each view, beside <see cref="Standing"/>.</para>
    /// <para>Expected outcome: The heaps of at most <see cref="MostPerHex"/> cells, none for no loss, and never a spot that <see cref="Standing"/> gives. Each lies where one of its cell's blocks stood, as wide as it, with a heap's own height and the step of the cell's level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Fallen(HexCell hex, int lost) =>
        [.. Shown(LostEntries(hex, lost)).SelectMany(entry => entry.Spots.Select((spot, index) => Heap(spot, entry, index)))];

    /// <summary>Gives the cells that carry a piece of rubble in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A rubble disk is left out only on the cells where a piece lies, so the cells that <see cref="Fallen"/> turns into spots are named here.</para>
    /// <para>When to use: For each explored hex, with the same <paramref name="lost"/> as <see cref="Fallen"/>.</para>
    /// <para>Expected outcome: One cell for each spot of <see cref="Fallen"/>, in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HexCell> FallenCells(HexCell hex, int lost) => [.. Shown(LostEntries(hex, lost)).SelectMany(entry => entry.Spots.Select(_ => entry.Cell))];

    /// <summary>Gives the cells that show blocks or heaps, at most <see cref="MostPerHex"/> of them.</summary>
    /// <param name="entries">The cells to look at, in order.</param>
    private static IEnumerable<UrbanCell> Shown(IEnumerable<UrbanCell> entries) => entries.Where(entry => !entry.Spots.IsEmpty).Take(MostPerHex);

    /// <summary>Gives the first entries of a hex's list, the cells that lost their city.</summary>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    private IEnumerable<UrbanCell> LostEntries(HexCell hex, int lost) =>
        _cells.TryGetValue(hex, out ImmutableArray<UrbanCell> list) ? list.Take(Math.Max(0, lost)) : [];

    /// <summary>One urban cell of a hex.</summary>
    /// <param name="Cell">The cell.</param>
    /// <param name="Level">The cell's level, from the map's start data.</param>
    /// <param name="Spots">The cell's blocks, empty when the cell takes none.</param>
    private readonly record struct UrbanCell(HexCell Cell, HintLevel Level, ImmutableArray<HintSpot> Spots);

    /// <summary>What placing a hex's blocks needs to know about the hex.</summary>
    /// <param name="Surface">The surface, for water.</param>
    /// <param name="Hex">The strategic hex.</param>
    /// <param name="Coin">The hex's middle, where its piece hovers.</param>
    /// <param name="Lattice">The hex's street grid, or null when it has no city on land.</param>
    private sealed record HexGround(MapSurface Surface, HexCell Hex, WorldPoint Coin, StreetLattice? Lattice);

    /// <summary>Where a block stands.</summary>
    /// <param name="Center">The middle of its square.</param>
    /// <param name="Yaw">The hex's city turn.</param>
    /// <param name="Side">The block's long side in world units.</param>
    private readonly record struct BlockPlace(WorldPoint Center, double Yaw, double Side);
}
