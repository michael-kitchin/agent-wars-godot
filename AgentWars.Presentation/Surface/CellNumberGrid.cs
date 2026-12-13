using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>Works out which cell each texel belongs to.</summary>
/// <remarks>
/// <para>Purpose: Asks <see cref="HexGrid.CellAt"/> as seldom as it can. The frame is cut into blocks of 64 by 64 texels that run in parallel. A block whose edge texels are all in one cell is that cell. Any other block is split in four and tried again, down to blocks less than 3 texels wide or high, which are looked up one by one. A looked-up texel is kept, so no texel is asked for twice.</para>
/// <para>When to use: By <see cref="SurfaceBuilder"/>.</para>
/// <para>Expected outcome: A cell number for each texel, the same as a direct lookup of every texel.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CellNumberGrid
{
    /// <summary>The side of the first blocks.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the unit of parallel work.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int BlockSize = 64;

    /// <summary>Marks a texel that has not been looked up.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the array itself remember each lookup.</para>
    /// <para>When to use: While filling.</para>
    /// <para>Expected outcome: 65,535, which is more than any number of cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const ushort Unknown = ushort.MaxValue;

    /// <summary>Fills the cell number of every texel.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the block search in parallel and checks for cancellation between blocks.</para>
    /// <para>When to use: Off the main thread, once for each surface.</para>
    /// <para>Expected outcome: One number for each texel, row by row. 0 is off the map.</para>
    /// </remarks>
    /// <param name="request">The frame, the cells and their resolution.</param>
    /// <param name="cancellation">Stops the work.</param>
    /// <exception cref="OperationCanceledException">The work was cancelled.</exception>
    /// <exception cref="ArgumentException">There are too many cells for a 16-bit number.</exception>
    public static ushort[] Fill(SurfaceRequest request, CancellationToken cancellation)
    {
        if (request.Cells.Length >= Unknown)
        {
            throw new ArgumentException("There are too many cells for a 16-bit cell number.", nameof(request));
        }

        SurfaceFrame frame = request.Frame;
        var numbers = new Dictionary<HexCell, ushort>(request.Cells.Length);
        for (int i = 0; i < request.Cells.Length; i++)
        {
            numbers[request.Cells[i]] = (ushort)(i + 1);
        }

        ushort[] result = new ushort[frame.Columns * frame.Rows];
        Array.Fill(result, Unknown);
        int blocksAcross = (frame.Columns + BlockSize - 1) / BlockSize;
        int blocksDown = (frame.Rows + BlockSize - 1) / BlockSize;
        var options = new ParallelOptions { CancellationToken = cancellation };
        Parallel.For(0, blocksAcross * blocksDown, options, block =>
        {
            int left = block % blocksAcross * BlockSize;
            int top = block / blocksAcross * BlockSize;
            FillBlock(request, numbers, result, (left, top, Math.Min(left + BlockSize, frame.Columns), Math.Min(top + BlockSize, frame.Rows)));
        });
        return result;
    }

    /// <summary>Fills one rectangle, splitting it when its edges disagree.</summary>
    /// <remarks>
    /// <para>Purpose: The recursive step of <see cref="Fill"/>.</para>
    /// <para>When to use: By <see cref="Fill"/> and itself.</para>
    /// <para>Expected outcome: Every texel of the rectangle holds its cell number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The frame, the cells and their resolution.</param>
    /// <param name="numbers">The number of each cell.</param>
    /// <param name="result">The array being filled.</param>
    /// <param name="box">The left, top, right and bottom of the rectangle. Right and bottom are exclusive.</param>
    private static void FillBlock(SurfaceRequest request, Dictionary<HexCell, ushort> numbers, ushort[] result, (int Left, int Top, int Right, int Bottom) box)
    {
        int width = box.Right - box.Left;
        int height = box.Bottom - box.Top;
        if (width < 3 || height < 3)
        {
            for (int row = box.Top; row < box.Bottom; row++)
            {
                for (int column = box.Left; column < box.Right; column++)
                {
                    Lookup(request, numbers, result, column, row);
                }
            }

            return;
        }

        ushort first = Lookup(request, numbers, result, box.Left, box.Top);
        bool same = true;
        for (int column = box.Left; column < box.Right && same; column++)
        {
            same = Lookup(request, numbers, result, column, box.Top) == first && Lookup(request, numbers, result, column, box.Bottom - 1) == first;
        }

        for (int row = box.Top; row < box.Bottom && same; row++)
        {
            same = Lookup(request, numbers, result, box.Left, row) == first && Lookup(request, numbers, result, box.Right - 1, row) == first;
        }

        if (same)
        {
            Fill(result, request.Frame.Columns, box, first);
            return;
        }

        int middleColumn = box.Left + (width / 2);
        int middleRow = box.Top + (height / 2);
        FillBlock(request, numbers, result, (box.Left, box.Top, middleColumn, middleRow));
        FillBlock(request, numbers, result, (middleColumn, box.Top, box.Right, middleRow));
        FillBlock(request, numbers, result, (box.Left, middleRow, middleColumn, box.Bottom));
        FillBlock(request, numbers, result, (middleColumn, middleRow, box.Right, box.Bottom));
    }

    /// <summary>Sets every texel of a rectangle to one number.</summary>
    /// <remarks>
    /// <para>Purpose: Skips lookups for a block that lies inside one cell.</para>
    /// <para>When to use: By <see cref="FillBlock"/>.</para>
    /// <para>Expected outcome: The rectangle holds the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The array being filled.</param>
    /// <param name="columns">The frame's columns.</param>
    /// <param name="box">The rectangle.</param>
    /// <param name="number">The number to write.</param>
    private static void Fill(ushort[] result, int columns, (int Left, int Top, int Right, int Bottom) box, ushort number)
    {
        for (int row = box.Top; row < box.Bottom; row++)
        {
            Array.Fill(result, number, (row * columns) + box.Left, box.Right - box.Left);
        }
    }

    /// <summary>Gives the cell number of one texel, asking the grid only the first time.</summary>
    /// <remarks>
    /// <para>Purpose: Looks up the center of the texel and keeps the answer in the result array.</para>
    /// <para>When to use: By <see cref="FillBlock"/>.</para>
    /// <para>Expected outcome: The number, 0 when the texel's cell is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The frame, the cells and their resolution.</param>
    /// <param name="numbers">The number of each cell.</param>
    /// <param name="result">The array being filled.</param>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    private static ushort Lookup(SurfaceRequest request, Dictionary<HexCell, ushort> numbers, ushort[] result, int column, int row)
    {
        int index = (row * request.Frame.Columns) + column;
        if (result[index] != Unknown)
        {
            return result[index];
        }

        LatLng point = request.Frame.LatLngAt(column + 0.5, row + 0.5);
        ushort number = numbers.TryGetValue(HexGrid.CellAt(point, request.Resolution), out ushort found) ? found : (ushort)0;
        result[index] = number;
        return number;
    }
}
