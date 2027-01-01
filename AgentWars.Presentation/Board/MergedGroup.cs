using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>One street square of a group: a block square, which holds a heap once its cell is lost, or a ruin square, which only ever holds a heap.</summary>
/// <remarks>
/// <para>Purpose: What a merged group is made of, with the cell that decides when the square is lost.</para>
/// <para>When to use: In a <see cref="MergedGroup"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The square's column on the hex's street grid.</param>
/// <param name="Row">The square's row.</param>
/// <param name="Place">The place of the square's cell in the order that the hex loses cities, from 0.</param>
/// <param name="Order">The square's number among its cell's blocks, or among its cell's ruins for a ruin square.</param>
/// <param name="Block">The single block of the square, or null for a ruin square.</param>
/// <param name="Level">The level that the block's height takes, or the cell's level for a ruin square.</param>
public readonly record struct GroupSquare(int Column, int Row, int Place, int Order, HintSpot? Block, HintLevel Level)
{
    /// <summary>Whether the ruin lies in its cell's own middle, on no square that was tested.</summary>
    public bool AtCellMiddle { get; init; }
}

/// <summary>Where a merged block stands and how wide it is, in the terms of a single block's spot.</summary>
/// <param name="Center">The middle.</param>
/// <param name="Width">The longer side as a factor of <see cref="HintKinds.BlockWidth"/>.</param>
/// <param name="StretchX">The share of the longer side along the city turn.</param>
/// <param name="StretchZ">The share of the longer side across it.</param>
public readonly record struct BlockFootprint(WorldPoint Center, double Width, double StretchX, double StretchZ);

/// <summary>One group of neighboring street squares of a hex at one merge step.</summary>
/// <remarks>
/// <para>Purpose: A built group is drawn as one block until its losses turn it into a heap. A rubble group, which has too few blocks, only ever shows a heap.</para>
/// <para>When to use: Made by <see cref="MergedGroupCutter"/>.</para>
/// <para>Expected outcome: A value that never changes during a match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The group's column, which is the square column divided by the step and rounded down.</param>
/// <param name="Row">The group's row.</param>
/// <param name="Built">Whether the group has enough blocks to be drawn as one.</param>
/// <param name="Needed">The lost squares from which a rubble group shows its heap.</param>
/// <param name="Squares">The squares, by column and then row.</param>
/// <param name="Heap">The heap that shows when the group is rubble.</param>
public sealed record MergedGroup(int Column, int Row, bool Built, int Needed, ImmutableArray<GroupSquare> Squares, HintSpot Heap)
{
    /// <summary>Where the merged block of a built group stands. It is unused for a rubble group.</summary>
    public BlockFootprint Footprint { get; init; }
}
