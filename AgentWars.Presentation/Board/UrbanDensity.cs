using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>How many blocks an urban cell takes by its level.</summary>
/// <remarks>
/// <para>Purpose: The one rule for how built up a cell looks, for the world map and battles: low cells have half as many blocks again as one each, and medium and high cells twice as many.</para>
/// <para>When to use: When the blocks of a map or a battle are prepared.</para>
/// <para>Expected outcome: Counts, and the low cells that take the extra block, the same every time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UrbanDensity
{
    /// <summary>Gives the blocks of a cell on the world map.</summary>
    /// <param name="level">The cell's level.</param>
    /// <param name="extra">Whether a low cell is one that takes the extra block.</param>
    public static int BlocksOf(HintLevel level, bool extra) => level != HintLevel.Low || extra ? 2 : 1;

    /// <summary>Picks the low cells of a hex that take a second block.</summary>
    /// <remarks>
    /// <para>Purpose: A cell cannot hold half a block, so every other low cell of a hex takes one more, in an order from a hash.</para>
    /// <para>When to use: Once for each hex.</para>
    /// <para>Expected outcome: Half of the cells, one more or fewer for an odd number by a hash of the hex.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="low">The low urban cells of the hex.</param>
    public static HashSet<HexCell> ExtraLowCells(HexCell hex, IEnumerable<HexCell> low)
    {
        ArgumentNullException.ThrowIfNull(low);
        int start = HintPlacement.Unit($"{hex}:density", 0, 0) < 0.5 ? 0 : 1;
        return [.. low.OrderBy(cell => HintPlacement.Unit($"{cell}:density", 0, 0)).ThenBy(cell => cell).Where((_, rank) => (rank + start) % 2 == 0)];
    }
}
