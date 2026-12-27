using System.Collections.Frozen;

namespace AgentWars.Presentation.Surface;

/// <summary>Gives each hex or cell of one kind its level.</summary>
/// <remarks>
/// <para>Purpose: The levels read as heights within a forest, a desert or a city, taller in the middle than at the edges.</para>
/// <para>When to use: Once, from the whole map's start terrain, so fog and lost cities never change a level.</para>
/// <para>Expected outcome: Two passes over a fixed set. A cell with three or more neighbors in the set is medium, and a cell with three or more medium neighbors is high.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class HintLevels
{
    /// <summary>How many neighbors raise a cell one level.</summary>
    public const int Threshold = 3;

    /// <summary>Gives the level of every cell of a set.</summary>
    /// <typeparam name="TCell">The kind of cell.</typeparam>
    /// <param name="cells">The cells of one kind.</param>
    /// <param name="neighbors">The cells next to a cell, without the cell itself. Those outside the set don't count.</param>
    public static IReadOnlyDictionary<TCell, HintLevel> Of<TCell>(IReadOnlySet<TCell> cells, Func<TCell, IEnumerable<TCell>> neighbors)
        where TCell : notnull
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(neighbors);
        var around = cells.ToDictionary(cell => cell, cell => neighbors(cell).Where(cells.Contains).ToArray());
        HashSet<TCell> medium = [.. cells.Where(cell => around[cell].Length >= Threshold)];
        return cells.ToFrozenDictionary(
            cell => cell,
            cell => around[cell].Count(medium.Contains) >= Threshold ? HintLevel.High : medium.Contains(cell) ? HintLevel.Medium : HintLevel.Low);
    }
}
