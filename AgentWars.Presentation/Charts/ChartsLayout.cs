namespace AgentWars.Presentation.Charts;

/// <summary>The sizes that the charts dialog works out from its height.</summary>
/// <remarks>
/// <para>Purpose: Ports chartBlockHeight and chartPlotHeight (chartsDialogState.ts) and the row-height rule of stripTimelineCore.ts, so Godot only lays out what these say.</para>
/// <para>When to use: By the dialog, each time it builds or resizes.</para>
/// <para>Expected outcome: Pure functions of whole pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChartsLayout
{
    /// <summary>The tallest row of a strip.</summary>
    /// <remarks>
    /// <para>Purpose: A strip with few rows does not grow past it.</para>
    /// <para>When to use: By <see cref="StripRowHeight"/>.</para>
    /// <para>Expected outcome: 22 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int RowHeightMax = 22;

    /// <summary>The shortest row of a strip.</summary>
    /// <remarks>
    /// <para>Purpose: Rows shrink to this to fit many sides in a block.</para>
    /// <para>When to use: By <see cref="StripRowHeight"/>.</para>
    /// <para>Expected outcome: 10 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int RowHeightMin = 10;

    /// <summary>The height of a strip's turn axis.</summary>
    /// <remarks>
    /// <para>Purpose: Taken from a strip's height before its rows are sized.</para>
    /// <para>When to use: By <see cref="StripRowHeight"/> and the strip drawing.</para>
    /// <para>Expected outcome: 18 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AxisHeight = 18;

    /// <summary>The width of a strip's column of names.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the rest of the width to the cells.</para>
    /// <para>When to use: By the strip drawing.</para>
    /// <para>Expected outcome: 120 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int LabelWidth = 120;

    /// <summary>The height of a line chart or strip block.</summary>
    /// <remarks>
    /// <para>Purpose: A block is at most a quarter of the dialog's height.</para>
    /// <para>When to use: When the dialog builds a block.</para>
    /// <para>Expected outcome: A quarter, rounded down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dialogHeight">The dialog's height in pixels.</param>
    /// <returns>The block's height.</returns>
    public static int BlockHeight(int dialogHeight) => dialogHeight / 4;

    /// <summary>The height of the plot inside a block.</summary>
    /// <remarks>
    /// <para>Purpose: What the title row leaves.</para>
    /// <para>When to use: When the dialog builds a block.</para>
    /// <para>Expected outcome: Not below 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dialogHeight">The dialog's height in pixels.</param>
    /// <param name="titleRowHeight">The height of the block's title row.</param>
    /// <returns>The plot's height.</returns>
    public static int PlotHeight(int dialogHeight, int titleRowHeight) => Math.Max(0, BlockHeight(dialogHeight) - titleRowHeight);

    /// <summary>The height of one row of a strip.</summary>
    /// <remarks>
    /// <para>Purpose: Rows are 22 pixels and shrink to no less than 10 to fit the block.</para>
    /// <para>When to use: When a strip draws.</para>
    /// <para>Expected outcome: A whole number from 10 to 22.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stripHeight">The height of the strip's plot, axis included.</param>
    /// <param name="rows">How many rows.</param>
    /// <returns>The row height.</returns>
    public static int StripRowHeight(int stripHeight, int rows) =>
        Math.Min(RowHeightMax, Math.Max(RowHeightMin, (stripHeight - AxisHeight) / Math.Max(1, rows)));

    /// <summary>Gives how many equal columns the relationship stacks take in a row.</summary>
    /// <remarks>
    /// <para>Purpose: The owner asked for the stacks centered in equal columns that fill the dialog's width, as the reference spreads them over its row. As many columns as fit the widest stack, never more than there are stacks, and a narrow dialog wraps them.</para>
    /// <para>When to use: Each time the stacks' row is laid out.</para>
    /// <para>Expected outcome: At least one column, and no more than the count of stacks. Zero stacks give one column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="width">The row's width.</param>
    /// <param name="widest">The width of the widest stack.</param>
    /// <param name="gap">The room between two columns.</param>
    /// <param name="count">How many stacks there are.</param>
    /// <returns>The number of columns.</returns>
    public static int StackColumns(float width, float widest, float gap, int count)
    {
        int fit = widest + gap <= 0f ? count : (int)Math.Floor((width + gap) / (widest + gap));
        return Math.Max(1, Math.Min(count, fit));
    }
}
