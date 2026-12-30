using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Battles;

/// <summary>Spreads the city of one battle cell into a cluster of small blocks in the squares of the battle's streets.</summary>
/// <remarks>
/// <para>Purpose: A city on the world map reads as many small blocks, one or two for each urban cell of a hex. A battle's cell is as wide as that hex, so it shows a cluster of blocks of the same build, a little larger, each in the middle of a street square (<see cref="StreetLattice"/>), and not one large box that stands through the unit coins.</para>
/// <para>When to use: By <see cref="BattleGround.UrbanSpots"/> and <see cref="BattleGround.RubbleSpots"/>.</para>
/// <para>Expected outcome: Up to <see cref="CountOf"/> squares for a cell, in an order from a hash of its id, clear of the cell's middle where the unit's piece stands and on land. The blocks stand at the city turn of the battle's hex and the heaps each at its own, and each block is lower than a piece's underside. A cell's blocks and heaps take the same squares.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleCityCluster
{
    /// <summary>How many blocks a battle cell shows before the extra ones of its level.</summary>
    public const int Count = 6;

    /// <summary>The least distance from the cell's middle to a block's, in world units, which keeps the piece's place clear.</summary>
    public const double ClearRadius = 1.9;

    /// <summary>The height of each heap against the cell's own, so the cluster has a ragged outline and not one height.</summary>
    private static readonly double[] HeapHeights = [1.0, 0.65, 0.85, 0.5, 0.95, 0.7];

    /// <summary>Gives the blocks of a cell of a level.</summary>
    /// <param name="level">The cell's level.</param>
    /// <returns>Half as many again as <see cref="Count"/> for a low cell, and twice as many for a medium or high one.</returns>
    public static int CountOf(HintLevel level) => level == HintLevel.Low ? Count + (Count / 2) : 2 * Count;

    /// <summary>Picks the squares that a cell's blocks, and the heaps that replace them, stand in.</summary>
    /// <remarks>
    /// <para>Purpose: The choice reads only the cell, the level and the ground, never what stands now, so a heap lies where its block stood.</para>
    /// <para>When to use: For each urban or rubble cell of a battle.</para>
    /// <para>Expected outcome: The first <see cref="CountOf"/> squares of the cell's hashed order that are at least <see cref="ClearRadius"/> from the middle and dry for the block's square and for the heap. Fewer where the cell has fewer.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="surface">The battle's surface, for water.</param>
    /// <param name="grid">The battle's street grid.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="level">The cell's level.</param>
    public static ImmutableArray<WorldPoint> Squares(MapSurface surface, StreetLattice grid, HexCell cell, HintLevel level)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(grid);
        WorldPoint middle = surface.Frame.WorldAt(HexGrid.Center(cell));
        double side = HintKinds.BlockWidth * HintKinds.BattleBlockScale * WidthOf(grid, level);
        ImmutableArray<WorldPoint>.Builder chosen = ImmutableArray.CreateBuilder<WorldPoint>();
        foreach (WorldPoint square in grid.SquaresIn(cell))
        {
            if (chosen.Count == CountOf(level))
            {
                break;
            }

            double x = StreetLattice.Short(square.X - middle.X, surface.Frame.Wraps ? surface.Frame.WorldWidth : 0.0);
            if (Math.Sqrt((x * x) + Math.Pow(square.Z - middle.Z, 2)) >= ClearRadius
                && HintPlacement.IsDry(surface, square, grid.Yaw, grid.Spacing, HintKind.Block)
                && HintPlacement.IsDry(surface, square, HeapYaw(cell, chosen.Count), side, HintKind.Rubble))
            {
                chosen.Add(square);
            }
        }

        return chosen.ToImmutable();
    }

    /// <summary>Gives the blocks of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Each of the first <see cref="Count"/> takes a height of its own in its cell's band (<see cref="UrbanHeights"/>) under the battle's top, and every added one a low height, with the width of the cell's level, shrunk to fit its square.</para>
    /// <para>When to use: For each urban cell of a battle that stands.</para>
    /// <para>Expected outcome: A block in each square, whose scale is its height in world units.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null grid.</para>
    /// </remarks>
    /// <param name="grid">The battle's street grid.</param>
    /// <param name="cell">The cell, whose hash spreads the heights.</param>
    /// <param name="level">The cell's level.</param>
    /// <param name="squares">The cell's squares (<see cref="Squares"/>).</param>
    public static ImmutableArray<HintSpot> Blocks(StreetLattice grid, HexCell cell, HintLevel level, ImmutableArray<WorldPoint> squares)
    {
        ArgumentNullException.ThrowIfNull(grid);
        double width = WidthOf(grid, level);
        string text = $"{cell}:{HintKind.Block}";
        return
        [
            .. squares.Select((square, index) =>
            {
                HintLevel tall = index < Count ? level : HintLevel.Low;
                var block = new HintSpot(square, grid.Yaw, UrbanHeights.Block(tall, HintPlacement.Unit(text, index, 3), UrbanHeights.BattleTop), ((2.0 * HintPlacement.Unit(text, index, 4)) - 1.0) * 0.08)
                {
                    Width = width,
                    Variant = tall == HintLevel.High ? HintMeshData.SteppedVariant : 0,
                };
                return UrbanFootprint.Apply(block, cell, index);
            }),
        ];
    }

    /// <summary>Gives the clearance lights of a battle map.</summary>
    /// <remarks>
    /// <para>Purpose: Up to <see cref="CityLightLook.MostPerHex"/> lights on the whole map, on the tallest standing blocks of high cells, with ties broken by a hash of the block.</para>
    /// <para>When to use: With the standing blocks of the battle (<see cref="BattleGround.UrbanSpots"/>), which hold no rubble.</para>
    /// <para>Expected outcome: No light without a high block.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="standing">The blocks of each cell.</param>
    public static ImmutableArray<CityLight> Lights(IReadOnlyDictionary<HexCell, ImmutableArray<HintSpot>> standing)
    {
        ArgumentNullException.ThrowIfNull(standing);
        return
        [
            .. standing.SelectMany(pair => pair.Value.Select((spot, index) => (Cell: pair.Key, Spot: spot, Text: $"{pair.Key}:light:{index}")))
                .Where(block => block.Spot.Variant == HintMeshData.SteppedVariant)
                .OrderByDescending(block => block.Spot.Scale * block.Spot.Height)
                .ThenBy(block => HintPlacement.Unit(block.Text, 0, 0))
                .ThenBy(block => block.Text, StringComparer.Ordinal)
                .Take(CityLightLook.MostPerHex)
                .Select(block => CityLightLook.On(block.Cell, block.Text, block.Spot)),
        ];
    }

    /// <summary>Gives the heaps of rubble of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A cell that lost its city shows heaps where the blocks stood, at a battle's own heap heights with the mild step of its level.</para>
    /// <para>When to use: For each rubble cell of a battle.</para>
    /// <para>Expected outcome: A heap in each square.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null grid.</para>
    /// </remarks>
    /// <param name="grid">The battle's street grid.</param>
    /// <param name="cell">The cell, whose hash sizes and turns the heaps.</param>
    /// <param name="level">The cell's level.</param>
    /// <param name="squares">The cell's squares (<see cref="Squares"/>).</param>
    public static ImmutableArray<HintSpot> Heaps(StreetLattice grid, HexCell cell, HintLevel level, ImmutableArray<WorldPoint> squares)
    {
        ArgumentNullException.ThrowIfNull(grid);
        HintStep step = HintKinds.StepOf(HintKind.Rubble, level);
        string text = $"{cell}:{HintKind.Block}";
        (double low, double high) = HintKinds.SizeOf(HintKind.Block);
        double size = low + (HintPlacement.Unit(text, 0, 3) * (high - low));
        return
        [
            .. squares.Select((square, index) => HintPlacement.ShapeHeap(new HintSpot(square, HeapYaw(cell, index), size * HeapHeights[index % HeapHeights.Length] * HintKinds.BattleBlockScale * HintKinds.RubbleHeightShare, ((2.0 * HintPlacement.Unit(text, index, 4)) - 1.0) * 0.08)
            {
                Height = step.HeightShare,
                Width = Math.Min(step.WidthShare, WidestOf(grid)),
            }, cell, index)),
        ];
    }

    /// <summary>Gives the widest width factor whose block fits between a grid's streets.</summary>
    /// <param name="grid">The grid.</param>
    private static double WidestOf(StreetLattice grid) => StreetSizes.BlockFit * grid.Spacing / (HintKinds.BlockWidth * HintKinds.BattleBlockScale);

    /// <summary>Gives the width factor of a level's blocks, shrunk to fit between the streets.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="level">The level.</param>
    private static double WidthOf(StreetLattice grid, HintLevel level) => Math.Min(HintKinds.StepOf(HintKind.Block, level).WidthShare, WidestOf(grid));

    /// <summary>Gives the turn of a heap, which keeps its own and not the city's.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="index">The heap's number in its cell.</param>
    private static double HeapYaw(HexCell cell, int index) => HintPlacement.Unit($"{cell}:{HintKind.Block}", index, 2) * 2.0 * Math.PI;
}
