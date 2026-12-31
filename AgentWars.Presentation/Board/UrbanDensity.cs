using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Which street squares of an urban cell hold a block, and which of its blocks are tall.</summary>
/// <remarks>
/// <para>Purpose: The one rule for how built up a city looks, for the world map and battles: about <see cref="FillShare"/> of the squares that a block may stand in hold one, and in a medium or high cell half of the blocks take the cell's own heights and half take low heights, while a low cell's blocks are all low.</para>
/// <para>When to use: When the blocks of a map or a battle are prepared.</para>
/// <para>Expected outcome: The same answer every time for the same cell, from hashes of the cell's id.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UrbanDensity
{
    /// <summary>The share of the squares a block may stand in that hold one.</summary>
    public const double FillShare = 0.9;

    /// <summary>Says whether a square that a block may stand in holds one.</summary>
    /// <remarks>
    /// <para>Purpose: Each square is chosen by a hash of its cell and its place in the cell's hashed order of squares, so about <see cref="FillShare"/> of them are filled and a smaller share would keep a subset of the same squares.</para>
    /// <para>When to use: For each square of a cell that passes every other test, in the order that <see cref="StreetLattice.SquaresIn"/> lists them.</para>
    /// <para>Expected outcome: True for about nine squares in ten.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="square">The square's number in the cell's hashed order.</param>
    public static bool Fills(HexCell cell, int square) => HintPlacement.Unit($"{cell}:fill", square, 0) < FillShare;

    /// <summary>Gives the level whose heights a block of a cell takes.</summary>
    /// <remarks>
    /// <para>Purpose: A medium or high cell mixes tall blocks with low ones, half and half, starting from a hash of the cell so that a cell of one block may get either.</para>
    /// <para>When to use: For each block of a cell, by its number in the cell.</para>
    /// <para>Expected outcome: The cell's level for every other block, and <see cref="HintLevel.Low"/> for the rest and for every block of a low cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="level">The cell's level.</param>
    /// <param name="index">The block's number in its cell.</param>
    public static HintLevel HeightOf(HexCell cell, HintLevel level, int index)
    {
        int start = HintPlacement.Unit($"{cell}:density", 0, 0) < 0.5 ? 0 : 1;
        return (index + start) % 2 == 0 ? level : HintLevel.Low;
    }
}
