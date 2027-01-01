using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The places where urban blocks stand in each hex of a match map, each the middle of a square of the hex's street grid (<see cref="StreetLattice"/>).</summary>
/// <remarks>
/// <para>Purpose: A hex's urban cells are tactical cells inside it, so the blocks of a match stand on them. Blocks stand on every standing urban cell of an explored hex, in about nine in ten of the cell's clear squares (<see cref="StreetLattice.SquaresIn"/>, <see cref="UrbanDensity"/>), which are also the only squares that the hex's streets draw (<see cref="Streets"/>), never on a cell that has a city name (its disk stands there), an airport or a seaport, or inside the coin's free circle. Heaps of rubble lie in that circle too, and on a cell that had no clear square, because they are low and a lost city should read as rubble all over. A hex has no cap on the cells that show blocks, so that a large city fills as much as a small one. The cities that a hex has lost are the first urban cells in cell order that are neither an airport nor a seaport, named or not, which is the rubble rule of <see cref="InfraMarks"/>, so a block never stands where rubble lies. The list is prepared once because about 343 tactical cells of each hex would otherwise be read on every turn.</para>
/// <para>When to use: Prepare it once on the loading worker, and ask <see cref="Standing"/> for each explored hex of each view.</para>
/// <para>Expected outcome: Equal results when prepared twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UrbanSpots
{
    /// <summary>What was prepared for each hex that has urban cells.</summary>
    private readonly Dictionary<HexCell, PreparedHex> _hexes;

    /// <summary>The street overlay of each hex that has a square where a block may stand.</summary>
    /// <remarks>
    /// <para>Purpose: The streets are drawn on the squares that can hold blocks, so they are prepared with the blocks.</para>
    /// <para>When to use: For the content of a match map.</para>
    /// <para>Expected outcome: One patch for each such hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StreetPatch> Streets { get; }

    /// <summary>Makes the list.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the prepared hexes.</para>
    /// <para>When to use: By <see cref="Prepare"/>.</para>
    /// <para>Expected outcome: A list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">What was prepared for each hex.</param>
    /// <param name="streets">The street patches.</param>
    private UrbanSpots(Dictionary<HexCell, PreparedHex> hexes, ImmutableArray<StreetPatch> streets)
    {
        _hexes = hexes;
        Streets = streets;
        SquareSize = Median([.. hexes.Values.Where(hex => hex.Cells.Any(cell => !cell.Spots.Blocks.IsEmpty)).Select(hex => hex.Lattice!.Spacing).Order()]);
    }

    /// <summary>The side of a typical street square of the map, in world units, which is the median of the hexes that have a block, and 0 when none does.</summary>
    /// <remarks>
    /// <para>Purpose: One size for a whole map, so that panning never changes which blocks merge.</para>
    /// <para>When to use: By the strategic map, to turn the camera's distance into pixels.</para>
    /// <para>Expected outcome: A value in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double SquareSize { get; }

    /// <summary>Gives the hexes that have urban cells, in cell order.</summary>
    internal IEnumerable<PreparedHex> Hexes => _hexes.Values.OrderBy(hex => hex.Hex);

    /// <summary>Gives what was prepared for a hex, or null for one without urban cells.</summary>
    /// <param name="hex">The strategic hex.</param>
    internal PreparedHex? Of(HexCell hex) => _hexes.GetValueOrDefault(hex);

    /// <summary>Gives the middle value of sorted numbers, or 0 for none.</summary>
    /// <param name="sorted">The numbers in order.</param>
    private static double Median(IReadOnlyList<double> sorted) =>
        sorted.Count == 0 ? 0.0 : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2.0;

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
        var hexes = new Dictionary<HexCell, PreparedHex>();
        ImmutableArray<StreetPatch>.Builder streets = ImmutableArray.CreateBuilder<StreetPatch>();
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            HexCell[] children = [.. map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Order()];
            StreetLattice? lattice = StreetLattice.For(map, frame, hex.Cell, children, StreetSizes.WorldSpacingShare);
            var ground = new HexGround(surface, hex.Cell, frame.WorldAt(HexGrid.Center(hex.Cell)), lattice);
            ImmutableArray<UrbanCell>.Builder urban = ImmutableArray.CreateBuilder<UrbanCell>();
            List<WorldPoint> squares = [];
            foreach (HexCell cell in children)
            {
                if (!map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) || !tactical.IsUrban || tactical.IsAirport || tactical.IsSeaport)
                {
                    continue;
                }

                HintLevel level = levels[cell];
                bool open = tactical.Terrain != TerrainKind.Water && !map.CityNames.ContainsKey(cell) && Math.Abs(HexGrid.Center(cell).Latitude) < frame.Projection.MaxAbsLatitude - 0.01;
                urban.Add(new UrbanCell(cell, level, open ? Blocks(ground, cell, level, squares) : CellSpots.None));
            }

            if (urban.Count > 0)
            {
                hexes[hex.Cell] = new PreparedHex(hex.Cell, ground.Coin, lattice, children.Where(cell => IsKept(map, cell)).ToHashSet(), urban.ToImmutable());
                if (lattice is not null && StreetGrid.Patch(lattice, hex.Cell, squares, lattice.Spacing / StreetSizes.WorldSpacingShare) is { } patch)
                {
                    streets.Add(patch);
                }
            }
        }

        return new UrbanSpots(hexes, streets.ToImmutable());
    }

    /// <summary>Says whether a cell shows a mark of its own, a city's disk or the sign of an airport or a seaport, which no merged block may cover.</summary>
    /// <param name="map">The map.</param>
    /// <param name="cell">The tactical cell.</param>
    private static bool IsKept(GameMap map, HexCell cell) =>
        map.CityNames.ContainsKey(cell) || (map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && (tactical.IsAirport || tactical.IsSeaport));

    /// <summary>Stands a cell's blocks in squares of the hex's streets, and finds the places where only rubble may lie.</summary>
    /// <remarks>
    /// <para>Purpose: One block in each square that it takes, shrunk to <see cref="StreetSizes.BlockFit"/> of the square where its level's width is wider. About nine in ten of the squares where a block may stand hold one, and the heights mix the cell's level with low ones (<see cref="UrbanDensity"/>). Blocks keep clear of the hex's piece, and heaps are low enough to lie under it, so the squares there are kept for the day the city is lost. A cell that no square serves, such as one at the edge of its hex, keeps its own middle for one heap.</para>
    /// <para>When to use: For each urban cell that may hold blocks.</para>
    /// <para>Expected outcome: The blocks, none when the cell has no clear square, and the places of the further heaps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The hex.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="level">The cell's level.</param>
    /// <param name="buildable">Receives every square of the cell where a block may stand, filled or not.</param>
    private static CellSpots Blocks(HexGround ground, HexCell cell, HintLevel level, List<WorldPoint> buildable)
    {
        if (ground.Lattice is not { } lattice)
        {
            return CellSpots.None;
        }

        double side = Math.Min(HintKinds.BlockWidth * HintKinds.StepOf(HintKind.Block, level).WidthShare, StreetSizes.BlockFit * lattice.Spacing);
        ImmutableArray<HintSpot>.Builder blocks = ImmutableArray.CreateBuilder<HintSpot>();
        ImmutableArray<WorldPoint> squares = lattice.SquaresIn(cell);
        List<(WorldPoint Square, int Number)> underPiece = [];
        for (int number = 0; number < squares.Length; number++)
        {
            int index = blocks.Count;
            if (IsUnderPiece(ground.Coin, squares[number]))
            {
                underPiece.Add((squares[number], number));
                continue;
            }

            if (!Stands(ground, cell, squares[number], side, index))
            {
                continue;
            }

            buildable.Add(squares[number]);
            if (UrbanDensity.Fills(cell, number))
            {
                blocks.Add(Block(new BlockPlace(squares[number], lattice.Yaw, side), cell, UrbanDensity.HeightOf(cell, level, index), index));
            }
        }

        // The heaps are numbered after the blocks, so that no block and no heap of a block changes its look.
        ImmutableArray<HintSpot>.Builder ruins = ImmutableArray.CreateBuilder<HintSpot>();
        foreach ((WorldPoint square, int number) in underPiece)
        {
            int index = blocks.Count + ruins.Count;
            if (UrbanDensity.Fills(cell, number) && Stands(ground, cell, square, side, index))
            {
                ruins.Add(Block(new BlockPlace(square, lattice.Yaw, side), cell, level, index));
            }
        }

        WorldPoint middle = lattice.Frame.WorldAt(HexGrid.Center(cell));
        bool atMiddle = blocks.Count + ruins.Count == 0 && !HintPlacement.IsWaterAt(ground.Surface, middle);
        if (atMiddle)
        {
            ruins.Add(Block(new BlockPlace(middle, lattice.Yaw, side), cell, level, 0));
        }

        return new CellSpots(blocks.ToImmutable(), ruins.ToImmutable()) { RuinAtMiddle = atMiddle };
    }

    /// <summary>Says whether a point is in the circle that a hex keeps free of blocks for its piece.</summary>
    /// <param name="coin">The hex's middle, where its piece hovers.</param>
    /// <param name="point">The point.</param>
    internal static bool IsUnderPiece(WorldPoint coin, WorldPoint point) =>
        Math.Sqrt(Math.Pow(point.X - coin.X, 2) + Math.Pow(point.Z - coin.Z, 2)) < HintPlacement.FreeRadius;

    /// <summary>Says whether a block, and the heap that would replace it, may stand in a square.</summary>
    /// <param name="ground">The hex.</param>
    /// <param name="cell">The cell, whose hash turns its heap.</param>
    /// <param name="square">The square's middle.</param>
    /// <param name="side">The block's side.</param>
    /// <param name="index">The block's number in its cell.</param>
    /// <returns>True when the square is on land, the heap is dry at its own turn and the block's width, and the block stays inside its hex. A heap is widened afterward, so only its middle is sure to be on land.</returns>
    private static bool Stands(HexGround ground, HexCell cell, WorldPoint square, double side, int index)
    {
        StreetLattice lattice = ground.Lattice!;
        return HintPlacement.IsDry(ground.Surface, square, lattice.Yaw, lattice.Spacing, HintKind.Block)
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
            if (!IsInHex(ground.Surface, ground.Hex, cell.Resolution, lattice.PointAt(u + (du * half), v + (dv * half))))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Says whether the tactical cell under a point belongs to a strategic hex.</summary>
    /// <param name="surface">The surface, which places the point.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="resolution">The resolution of the map's tactical cells.</param>
    /// <param name="point">The point.</param>
    internal static bool IsInHex(MapSurface surface, HexCell hex, int resolution, WorldPoint point) =>
        HexGrid.Parent(HexGrid.CellAt(surface.Frame.LatLngAtWorld(point.X, point.Z), resolution), hex.Resolution) == hex;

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
    /// <para>Purpose: A heap keeps its own size from the hash, not the block's banded height, with the mild step of its cell's level, lies where the block did, at a turn of its own, and takes a shape, a squash and a widening of its cell (<see cref="HintPlacement.ShapeHeap"/>).</para>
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

    /// <summary>Tells whether a hex has any urban cells to show.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the changes skip every other hex.</para>
    /// <para>When to use: By the bookkeeping of the blocks.</para>
    /// <para>Expected outcome: True for a hex with urban cells that are not airports or seaports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex.</param>
    public bool Has(HexCell hex) => _hexes.ContainsKey(hex);

    /// <summary>Gives the blocks that stand in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Skips the first <paramref name="lost"/> urban cells, which lie in rubble, and takes the blocks of the rest.</para>
    /// <para>When to use: For each explored hex of each view.</para>
    /// <para>Expected outcome: The blocks, empty for a hex that is not in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Standing(HexCell hex, int lost) =>
        [.. CellsOf(hex).Skip(Math.Max(0, lost)).SelectMany(entry => entry.Spots.Blocks)];

    /// <summary>Gives the clearance lights of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The tallest standing high block of each high cell carries a light, so the lights grow with the city, and only the <see cref="CityLightLook.MostPerHex"/> tallest of them in a hex, with ties broken by a hash of the cell. A lost block leaves the pick and the next tallest takes its place.</para>
    /// <para>When to use: For each explored hex of each view, with the same <paramref name="lost"/> as <see cref="Standing"/>.</para>
    /// <para>Expected outcome: No light for a hex without a high block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<CityLight> Lights(HexCell hex, int lost) =>
    [
        .. CellsOf(hex).Skip(Math.Max(0, lost))
            .Where(entry => entry.Spots.Blocks.Any(IsTall))
            .Select(entry => (entry.Cell, Spot: entry.Spots.Blocks.Where(IsTall).OrderByDescending(spot => spot.Scale * spot.Height).First()))
            .OrderByDescending(pick => pick.Spot.Scale * pick.Spot.Height)
            .ThenBy(pick => HintPlacement.Unit($"{pick.Cell}:light", 0, 0))
            .Take(CityLightLook.MostPerHex)
            .Select(pick => CityLightLook.On(pick.Cell, $"{pick.Cell}:light", pick.Spot)),
    ];

    /// <summary>Gives the pieces of rubble that lie in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Takes exactly the first <paramref name="lost"/> entries of the hex's list, cells without blocks included, so it and <see cref="Standing"/> split the one list at the same place.</para>
    /// <para>When to use: For each explored hex of each view, beside <see cref="Standing"/>.</para>
    /// <para>Expected outcome: The heaps of the lost cells, none for no loss, and never a spot that <see cref="Standing"/> gives. Each lies where one of its cell's blocks stood, or where a block had to leave room for the hex's piece or for the edge of the hex, as wide as it or up to three times as wide, with a heap's own height and the step of the cell's level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Fallen(HexCell hex, int lost) =>
        [.. LostEntries(hex, lost).SelectMany(entry => entry.Spots.All.Select((spot, index) => Heap(spot, entry, index)))];

    /// <summary>Gives the heaps that smoke may rise from.</summary>
    /// <remarks>
    /// <para>Purpose: Smoke from a heap under the hex's piece would cover the piece, so those heaps give none while another heap can.</para>
    /// <para>When to use: For each explored hex of each view, with the same <paramref name="lost"/> as <see cref="Fallen"/>.</para>
    /// <para>Expected outcome: The heaps of <see cref="Fallen"/> outside the hex's middle, or all of them when they all lie in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Smoking(HexCell hex, int lost)
    {
        ImmutableArray<HintSpot> heaps = Fallen(hex, lost);
        if (heaps.IsEmpty)
        {
            return heaps;
        }

        ImmutableArray<HintSpot> beside = [.. heaps.Where(heap => !IsUnderPiece(_hexes[hex].Coin, heap.Point))];
        return beside.IsEmpty ? heaps : beside;
    }

    /// <summary>Gives the cells that carry a piece of rubble in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A rubble disk is left out only on the cells where a piece lies, so the cells that <see cref="Fallen"/> turns into spots are named here.</para>
    /// <para>When to use: For each explored hex, with the same <paramref name="lost"/> as <see cref="Fallen"/>.</para>
    /// <para>Expected outcome: One cell for each spot of <see cref="Fallen"/>, in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HexCell> FallenCells(HexCell hex, int lost) => [.. LostEntries(hex, lost).SelectMany(entry => entry.Spots.All.Select(_ => entry.Cell))];

    /// <summary>Says whether a block takes a high cell's heights, which give it a stepped top.</summary>
    /// <param name="spot">The block.</param>
    private static bool IsTall(HintSpot spot) => spot.Variant == HintMeshData.SteppedVariant;

    /// <summary>Gives the first entries of a hex's list, the cells that lost their city.</summary>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    private IEnumerable<UrbanCell> LostEntries(HexCell hex, int lost) =>
        CellsOf(hex).Take(Math.Max(0, lost));

    /// <summary>Gives the urban cells of a hex in the order that cities are lost, none for a hex that is not in the list.</summary>
    /// <param name="hex">The strategic hex.</param>
    private ImmutableArray<UrbanCell> CellsOf(HexCell hex) => _hexes.TryGetValue(hex, out PreparedHex? prepared) ? prepared.Cells : [];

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
