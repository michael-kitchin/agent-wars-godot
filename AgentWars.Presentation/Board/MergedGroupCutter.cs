using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Cuts the street squares of a hex into the groups of a merge step, and fits a block and a heap to each.</summary>
/// <remarks>
/// <para>Purpose: As the view pulls back, neighboring blocks are drawn as one larger block and neighboring heaps as one larger heap. The groups come from the hex's own street grid, so a group never crosses a hex, and they depend on nothing but the map, so panning and the order of loading change nothing.</para>
/// <para>When to use: Once for each hex and step above 1, on the loading worker.</para>
/// <para>Expected outcome: Groups by column and then row, the same for equal input.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MergedGroupCutter
{
    /// <summary>The share of a rectangle of squares that its block or heap covers, which leaves a gap between neighbors.</summary>
    public const double FootprintShare = 0.78;

    /// <summary>The most that a fitted block or heap is narrowed, as a share of its size before any spread.</summary>
    public const double LeastShare = 0.25;

    /// <summary>The highest a merged heap may stand, in world units, just under its limit of 0.75.</summary>
    private const double MostHeapHeight = 0.74;

    /// <summary>The factor by which a block or heap is narrowed at each try.</summary>
    private const double Narrowing = 0.9;

    /// <summary>The side of a heap, in squares, for the square root of the squares that it stands for. With it the rubble of a lost city covers about as much ground at every step.</summary>
    private const double HeapSidePerSquare = 1.25;

    /// <summary>The most times that the longer side of a merged block may be its shorter one, so that a row of blocks never becomes a bar.</summary>
    private const int MostLonger = 2;

    /// <summary>Gives the block squares from which a group is drawn as one, and the lost squares from which a group with fewer shows its heap.</summary>
    /// <remarks>
    /// <para>Purpose: A spread-out city has only a few blocks in each group. Asking for a share of the group's squares thinned such a city to a few buildings at wide views, so the number stays about the blocks of one urban cell.</para>
    /// <para>When to use: For each step above 1.</para>
    /// <para>Expected outcome: 2 for the two finest steps, where groups are many and small, and 3 from 4 on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The squares along each side of a group.</param>
    public static int NeededFor(int step) => step < 4 ? 2 : 3;

    /// <summary>Gives the groups of a hex at a step.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the block and ruin squares, decides which groups are built, and fits each group's block and heap to its hex and to dry land.</para>
    /// <para>When to use: For a step above 1.</para>
    /// <para>Expected outcome: Every group that holds a square. A hex with a block has at least one built group.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="spots">The prepared urban cells.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="step">The squares along each side of a group.</param>
    public static ImmutableArray<MergedGroup> Cut(MapSurface surface, UrbanSpots spots, HexCell hex, int step)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(spots);
        if (spots.Of(hex) is not { Lattice: { } lattice } prepared)
        {
            return [];
        }

        var ground = new MergeGround(surface, prepared);
        int needed = NeededFor(step);
        GroupSquare[] squares = [.. SquaresOf(prepared, lattice).Values.OrderBy(square => square.Column).ThenBy(square => square.Row)];
        var groups = squares
            .GroupBy(square => (Column: FloorDivide(square.Column, step), Row: FloorDivide(square.Row, step)))
            .OrderBy(group => group.Key.Column).ThenBy(group => group.Key.Row)
            .Select(group => (group.Key.Column, group.Key.Row, Squares: group.ToImmutableArray(), Blocks: group.Count(square => square.Block is not null)))
            .ToList();
        bool anyBlocks = groups.Any(group => group.Blocks > 0);
        bool anyBuilt = groups.Any(group => group.Blocks >= needed);

        // A small town keeps its fullest group, however few blocks it has.
        (int Column, int Row)? fullest = anyBlocks && !anyBuilt
            ? groups.OrderByDescending(group => group.Blocks).ThenBy(group => HintPlacement.Unit(Text(hex, step, group.Column, group.Row), 0, 0)).Select(group => (group.Column, group.Row)).First()
            : null;

        // A hex of heaps alone shows the group of the first city that it can lose, which never changes.
        (int Column, int Row)? first = !anyBlocks && squares.Length > 0
            ? squares.OrderBy(square => square.Place).ThenBy(square => square.Order).Select(square => (FloorDivide(square.Column, step), FloorDivide(square.Row, step))).First()
            : null;
        return
        [
            .. groups.Select(group =>
            {
                bool built = group.Blocks > 0 && (group.Blocks >= needed || fullest == (group.Column, group.Row));
                var merged = new MergedGroup(group.Column, group.Row, built, first == (group.Column, group.Row) ? 1 : needed, group.Squares, HeapOf(ground, group.Squares, Text(hex, step, group.Column, group.Row)));
                return built ? merged with { Footprint = BlockOf(ground, group.Squares, step) } : merged;
            }),
        ];
    }

    /// <summary>Gives the hash text of a group.</summary>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="step">The step.</param>
    /// <param name="column">The group's column.</param>
    /// <param name="row">The group's row.</param>
    internal static string Text(HexCell hex, int step, int column, int row) => $"{hex}:merge:{step}:{column}:{row}";

    /// <summary>Divides and rounds down, so that groups keep their size on both sides of the hex's middle.</summary>
    /// <remarks>
    /// <para>Purpose: C# division rounds toward zero, which would make one group twice as large where the coordinates change sign.</para>
    /// <para>When to use: To find the group of a square.</para>
    /// <para>Expected outcome: The quotient, rounded down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The square's coordinate.</param>
    /// <param name="step">The step.</param>
    public static int FloorDivide(int value, int step) => (int)Math.Floor((double)value / step);

    /// <summary>Finds the largest rectangle of allowed squares inside a span, at most twice as long as it is wide.</summary>
    /// <remarks>
    /// <para>Purpose: A block or heap covers only ground that is free, so it is fitted to such a rectangle.</para>
    /// <para>When to use: For each group.</para>
    /// <para>Expected outcome: The rectangle of the most squares that holds a counted one, with ties broken by the most counted squares inside, then the lowest column, the lowest row and the larger width. A width of 0 when no counted square is allowed.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="span">The span that is searched.</param>
    /// <param name="allowed">Says whether a square may be covered.</param>
    /// <param name="counted">The squares that the block or heap stands for.</param>
    public static (int Column, int Row, int Width, int Height) LargestRectangle(SquareSpan span, Func<(int Column, int Row), bool> allowed, IReadOnlySet<(int Column, int Row)> counted)
    {
        ArgumentNullException.ThrowIfNull(allowed);
        ArgumentNullException.ThrowIfNull(counted);
        (int Column, int Row, int Width, int Height) best = default;
        (int Area, int Counted) score = default;

        // Columns, then rows, then widths from the largest: the first rectangle of a score is the one that wins its ties.
        for (int column = span.Left; column <= span.Right; column++)
        {
            for (int row = span.Top; row <= span.Bottom; row++)
            {
                for (int width = span.Right - column + 1; width >= 1; width--)
                {
                    for (int height = 1; height <= Math.Min(span.Bottom - row + 1, MostLonger * width); height++)
                    {
                        (bool clear, int inside) = Read(column, row, width, height);
                        if (!clear)
                        {
                            break;
                        }

                        if (width <= MostLonger * height && inside > 0 && (width * height > score.Area || (width * height == score.Area && inside > score.Counted)))
                        {
                            (best, score) = ((column, row, width, height), (width * height, inside));
                        }
                    }
                }
            }
        }

        return best;

        (bool Clear, int Inside) Read(int column, int row, int width, int height)
        {
            int inside = 0;
            for (int c = column; c < column + width; c++)
            {
                for (int r = row; r < row + height; r++)
                {
                    if (!allowed((c, r)))
                    {
                        return (false, 0);
                    }

                    inside += counted.Contains((c, r)) ? 1 : 0;
                }
            }

            return (true, inside);
        }
    }

    /// <summary>Gives the column and row of the square that holds a point.</summary>
    /// <param name="lattice">The grid.</param>
    /// <param name="point">The point.</param>
    private static (int Column, int Row) SquareOf(StreetLattice lattice, WorldPoint point)
    {
        (double u, double v) = lattice.GridOf(point);
        return ((int)Math.Floor(u), (int)Math.Floor(v));
    }

    /// <summary>Gives the block and ruin squares of a hex, each once, with a block square winning over a ruin.</summary>
    /// <param name="prepared">The hex.</param>
    /// <param name="lattice">Its grid.</param>
    private static Dictionary<(int, int), GroupSquare> SquaresOf(PreparedHex prepared, StreetLattice lattice)
    {
        var squares = new Dictionary<(int, int), GroupSquare>();
        for (int place = 0; place < prepared.Cells.Length; place++)
        {
            UrbanCell entry = prepared.Cells[place];
            for (int order = 0; order < entry.Spots.Blocks.Length; order++)
            {
                HintSpot block = entry.Spots.Blocks[order];
                (int column, int row) = SquareOf(lattice, block.Point);
                squares[(column, row)] = new GroupSquare(column, row, place, order, block, UrbanDensity.HeightOf(entry.Cell, entry.Level, order));
            }
        }

        for (int place = 0; place < prepared.Cells.Length; place++)
        {
            UrbanCell entry = prepared.Cells[place];
            for (int order = 0; order < entry.Spots.Ruins.Length; order++)
            {
                (int column, int row) = SquareOf(lattice, entry.Spots.Ruins[order].Point);
                squares.TryAdd((column, row), new GroupSquare(column, row, place, order, null, entry.Level) { AtCellMiddle = entry.Spots.RuinAtMiddle });
            }
        }

        return squares;
    }

    /// <summary>Fits the block of a built group to a rectangle of free squares inside the span of its blocks.</summary>
    /// <remarks>
    /// <para>Purpose: A merged block spans the open ground between its blocks, as a city does, and keeps off everything that a single block keeps off (<see cref="MergeGround.TakesBlock"/>). Where its sides still reach over the hex's edge or water it is narrowed, and where that never helps it takes the place of its tallest single block.</para>
    /// <para>When to use: For each built group.</para>
    /// <para>Expected outcome: A footprint whose sides lie in the hex on dry land.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The hex's ground.</param>
    /// <param name="squares">The group's squares.</param>
    /// <param name="step">The squares along each side of the group.</param>
    private static BlockFootprint BlockOf(MergeGround ground, ImmutableArray<GroupSquare> squares, int step)
    {
        StreetLattice lattice = ground.Lattice;
        HashSet<(int Column, int Row)> blocks = [.. squares.Where(square => square.Block is not null).Select(square => (square.Column, square.Row))];
        var rectangle = LargestRectangle(SquareSpan.Of(blocks).Widened(step), ground.TakesBlock, blocks);
        (double u, double v) = (rectangle.Column + (rectangle.Width / 2.0), rectangle.Row + (rectangle.Height / 2.0));
        for (double share = 1.0; share >= LeastShare; share *= Narrowing)
        {
            double across = FootprintShare * rectangle.Width * share;
            double down = FootprintShare * rectangle.Height * share;
            if (SidesAreFree(ground, (u, v, across, down)))
            {
                double longer = Math.Max(across, down);
                return new BlockFootprint(lattice.PointAt(u, v), longer * lattice.Spacing / HintKinds.BlockWidth, across / longer, down / longer);
            }
        }

        HintSpot tallest = squares.Where(square => square.Block is not null).Select(square => square.Block!).MaxBy(block => block.Scale * block.Height)!;
        return new BlockFootprint(tallest.Point, tallest.Width, tallest.StretchX, tallest.StretchZ);
    }

    /// <summary>Says whether the outline of a rectangle on the grid lies in its hex and on dry land, tested at least every half square.</summary>
    /// <param name="ground">The hex's ground.</param>
    /// <param name="rectangle">The middle and the sides, in grid units.</param>
    private static bool SidesAreFree(MergeGround ground, (double U, double V, double Across, double Down) rectangle)
    {
        // An even count of parts, so that the middle of each side is tested.
        int alongU = 2 * (int)Math.Ceiling(rectangle.Across);
        int alongV = 2 * (int)Math.Ceiling(rectangle.Down);
        bool Free(double du, double dv) =>
            ground.IsOnLand(ground.Lattice.PointAt(rectangle.U + (du * rectangle.Across / 2.0), rectangle.V + (dv * rectangle.Down / 2.0)));

        return Enumerable.Range(0, alongU + 1).All(part => Free((2.0 * part / alongU) - 1.0, -1.0) && Free((2.0 * part / alongU) - 1.0, 1.0))
            && Enumerable.Range(1, alongV - 1).All(part => Free(-1.0, (2.0 * part / alongV) - 1.0) && Free(1.0, (2.0 * part / alongV) - 1.0));
    }

    /// <summary>Fits the heap of a group, narrowed until it lies in its hex on dry land, or to its least width where nothing fits.</summary>
    /// <remarks>
    /// <para>Purpose: A merged heap takes the build's heap shapes and spreads as far as a single heap does, in squares of its group, so that the heaps of a lost city run into each other and it stays one field of rubble. Its height grows by the square root of the squares that it spans, so that a small heap never becomes a spike.</para>
    /// <para>When to use: For each group.</para>
    /// <para>Expected outcome: A heap at most <see cref="HintKinds.RubbleSpread"/> times as wide as the share of its rectangle, and under 0.75 units high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The hex's ground.</param>
    /// <param name="squares">The group's squares.</param>
    /// <param name="text">The group's hash text.</param>
    private static HintSpot HeapOf(MergeGround ground, ImmutableArray<GroupSquare> squares, string text)
    {
        StreetLattice lattice = ground.Lattice;
        text += ":heap";
        HashSet<(int Column, int Row)> tested = [.. squares.Where(square => !square.AtCellMiddle).Select(square => (square.Column, square.Row))];
        WorldPoint center;
        double longer = 1.0;
        if (tested.Count == 0)
        {
            // A ruin in its cell's own middle is on no tested square, so its point is used as it is.
            GroupSquare alone = squares[0];
            center = ground.Hex.Cells[alone.Place].Spots.Ruins[alone.Order].Point;
        }
        else
        {
            var rectangle = LargestRectangle(SquareSpan.Of(tested), ground.TakesHeap, tested);
            center = lattice.PointAt(rectangle.Column + (rectangle.Width / 2.0), rectangle.Row + (rectangle.Height / 2.0));

            // A few squares far apart leave little rubble, so the heap is no wider than they would cover side by side.
            longer = Math.Min(Math.Max(rectangle.Width, rectangle.Height), HeapSidePerSquare * Math.Sqrt(tested.Count));
        }

        HintLevel level = squares.Max(square => square.Level);
        (double low, double high) = HintKinds.SizeOf(HintKind.Rubble);
        var unshaped = new HintSpot(center, HintPlacement.Unit(text, 0, 2) * 2.0 * Math.PI, low + (HintPlacement.Unit(text, 0, 3) * (high - low)), ((2.0 * HintPlacement.Unit(text, 0, 4)) - 1.0) * 0.08)
        {
            Height = HintKinds.StepOf(HintKind.Rubble, level).HeightShare,
            Width = FootprintShare * longer * lattice.Spacing / HintKinds.BlockWidth,
        };
        HintSpot heap = HintPlacement.ShapeHeap(unshaped, text, 0);
        double spread = heap.Width / unshaped.Width;
        double width = heap.Width;
        double least = unshaped.Width * LeastShare;
        while (width > least && !HeapFits(ground, heap with { Width = width }))
        {
            width = Math.Max(width * Narrowing, least);
        }

        double spanned = HintKinds.BlockWidth * width / (FootprintShare * lattice.Spacing * spread);
        double height = heap.Height * (spanned < 1.0 ? spanned : Math.Sqrt(spanned));
        return heap with { Width = width, Height = Math.Min(height, MostHeapHeight / heap.Scale) };
    }

    /// <summary>Says whether the outline of a heap is dry and in its hex.</summary>
    /// <param name="ground">The hex's ground.</param>
    /// <param name="heap">The heap.</param>
    private static bool HeapFits(MergeGround ground, HintSpot heap)
    {
        double scale = HintKinds.BlockWidth * heap.Width;
        if (!HintPlacement.IsDry(ground.Surface, heap.Point, heap.Yaw, scale, HintKind.Rubble))
        {
            return false;
        }

        ImmutableArray<double> reaches = HintFootprint.Reaches(HintKind.Rubble);
        for (int step = 0; step < reaches.Length; step++)
        {
            double angle = step * Math.Tau / reaches.Length;
            double x = Math.Cos(angle) * reaches[step] * scale;
            double z = Math.Sin(angle) * reaches[step] * scale;

            // A turn about the up axis takes +X toward -Z, as the client's basis does.
            var point = new WorldPoint(heap.Point.X + (x * Math.Cos(heap.Yaw)) + (z * Math.Sin(heap.Yaw)), heap.Point.Z - (x * Math.Sin(heap.Yaw)) + (z * Math.Cos(heap.Yaw)));
            if (!ground.IsInHex(point))
            {
                return false;
            }
        }

        return true;
    }
}
