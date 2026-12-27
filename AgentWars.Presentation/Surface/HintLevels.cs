using System.Collections.Frozen;

namespace AgentWars.Presentation.Surface;

/// <summary>Gives each hex or cell of one kind its level.</summary>
/// <remarks>
/// <para>Purpose: The levels read as heights within a forest, a desert or a city, taller in the middle than at most of its edge.</para>
/// <para>When to use: Once, from the whole map's start terrain, so fog and lost cities never change a level.</para>
/// <para>Expected outcome: Two passes over a fixed set. A cell with at least <see cref="Threshold"/> neighbors in the set, at any level, is medium, and a medium cell with at least <see cref="Threshold"/> medium neighbors is high. A neighbor off the map, which the grid still names, is outside the set.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class HintLevels
{
    /// <summary>How many neighbors raise a cell one level: four of six, the lowest number that gives high hexes in the forests and deserts of the world maps while most of a region's rim stays lower.</summary>
    public const int Threshold = 4;

    /// <summary>Gives the level of every cell of a set.</summary>
    /// <remarks>
    /// <para>Purpose: The owner's rule of at least four neighbors of the kind for medium and at least four medium neighbors for high.</para>
    /// <para>When to use: With the cells of one kind and the grid's neighbors.</para>
    /// <para>Expected outcome: A level for each cell of the set. A lone cell, a line and the corners of a region stay low.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <typeparam name="TCell">The kind of cell.</typeparam>
    /// <param name="cells">The cells of one kind.</param>
    /// <param name="neighbors">The cells next to a cell, without the cell itself. Those outside the set don't count.</param>
    /// <returns>The level of each cell.</returns>
    public static IReadOnlyDictionary<TCell, HintLevel> Of<TCell>(IReadOnlySet<TCell> cells, Func<TCell, IEnumerable<TCell>> neighbors)
        where TCell : notnull
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(neighbors);
        var around = cells.ToDictionary(cell => cell, cell => neighbors(cell).Where(cells.Contains).ToArray());
        HashSet<TCell> medium = [.. cells.Where(cell => around[cell].Length >= Threshold)];
        return cells.ToFrozenDictionary(
            cell => cell,
            cell => medium.Contains(cell) && around[cell].Count(medium.Contains) >= Threshold ? HintLevel.High : medium.Contains(cell) ? HintLevel.Medium : HintLevel.Low);
    }
}
