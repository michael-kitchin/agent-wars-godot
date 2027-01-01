namespace AgentWars.Presentation.Board;

/// <summary>A rectangle of street squares, by its first and last columns and rows.</summary>
/// <param name="Left">The lowest column.</param>
/// <param name="Right">The highest column.</param>
/// <param name="Top">The lowest row.</param>
/// <param name="Bottom">The highest row.</param>
public readonly record struct SquareSpan(int Left, int Right, int Top, int Bottom)
{
    /// <summary>Gives the span of some squares.</summary>
    /// <remarks>
    /// <para>Purpose: A block or heap is fitted inside the span of the squares that it stands for.</para>
    /// <para>When to use: Before a rectangle is searched.</para>
    /// <para>Expected outcome: The smallest span that holds every square.</para>
    /// </remarks>
    /// <param name="squares">The squares, at least one.</param>
    /// <exception cref="ArgumentNullException">The list is null.</exception>
    public static SquareSpan Of(IReadOnlyCollection<(int Column, int Row)> squares)
    {
        ArgumentNullException.ThrowIfNull(squares);
        return new SquareSpan(squares.Min(square => square.Column), squares.Max(square => square.Column), squares.Min(square => square.Row), squares.Max(square => square.Row));
    }

    /// <summary>Widens the span to at least half of its group in each direction, and never past the group.</summary>
    /// <remarks>
    /// <para>Purpose: At the widest steps the few blocks of a small town span one or two squares, and a block of that size would be a speck again.</para>
    /// <para>When to use: For a merged block. A heap spreads by itself.</para>
    /// <para>Expected outcome: The same span where it is already half a group wide and high. Otherwise squares are added on both sides, and on one where the group ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The squares along each side of a group. The span lies in one group.</param>
    public SquareSpan Widened(int step)
    {
        (int left, int right) = Widen(Left, Right, step);
        (int top, int bottom) = Widen(Top, Bottom, step);
        return new SquareSpan(left, right, top, bottom);
    }

    /// <summary>Widens one direction.</summary>
    /// <param name="low">The first column or row.</param>
    /// <param name="high">The last one.</param>
    /// <param name="step">The squares along the side of a group.</param>
    private static (int Low, int High) Widen(int low, int high, int step)
    {
        int length = Math.Max(high - low + 1, (step + 1) / 2);
        int first = MergedGroupCutter.FloorDivide(low, step) * step;
        int start = Math.Clamp(low - ((length - (high - low + 1)) / 2), first, first + step - length);
        return (start, start + length - 1);
    }
}
