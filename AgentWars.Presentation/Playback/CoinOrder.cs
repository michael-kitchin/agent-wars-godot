using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Playback;

/// <summary>Orders a pool of coins so that each pile meets the coin that already shows its hex.</summary>
/// <remarks>
/// <para>Purpose: Piles take the coins of the pool in order, so one new pile would move every later pile to another coin, and writing all of them again stops the picture for a moment. A coin that keeps its hex has little or nothing to write.</para>
/// <para>When to use: By the unit layer, when the piles of a playback change.</para>
/// <para>Expected outcome: The same coins in another order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CoinOrder
{
    /// <summary>Swaps coins so that the first ones fit the piles.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the coin of each pile's hex, and gives a pile on a new hex a coin that shows no pile.</para>
    /// <para>When to use: Before the piles are placed on the first coins of the pool.</para>
    /// <para>Expected outcome: Coin number i shows the hex of pile number i whenever one of the old coins did. Only a pool with fewer coins than piles can break that, because the caller then has to make coins anyway.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <typeparam name="T">The coin.</typeparam>
    /// <param name="pool">The pool, changed in place.</param>
    /// <param name="cellOf">Gives the hex that a coin shows.</param>
    /// <param name="shown">How many of the first coins show a pile now, each on its own hex.</param>
    /// <param name="cells">The hexes of the piles to show, each once.</param>
    /// <returns>One more than the highest index that was swapped, or 0. The caller must hide a coin that it no longer uses up to there.</returns>
    public static int Keep<T>(IList<T> pool, Func<T, HexCell> cellOf, int shown, IReadOnlyList<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(cellOf);
        ArgumentNullException.ThrowIfNull(cells);
        HashSet<HexCell> needed = [.. cells];
        Dictionary<HexCell, int> coinOf = [];
        for (int index = 0; index < shown; index++)
        {
            HexCell cell = cellOf(pool[index]);
            if (needed.Contains(cell))
            {
                coinOf[cell] = index;
            }
        }

        bool IsFree(int index) => !coinOf.TryGetValue(cellOf(pool[index]), out int coin) || coin != index;

        int touched = 0;
        for (int index = 0; index < cells.Count && index < pool.Count; index++)
        {
            if (!coinOf.TryGetValue(cells[index], out int wanted))
            {
                wanted = index;
                while (wanted < pool.Count && !IsFree(wanted))
                {
                    wanted++;
                }
            }

            if (wanted == index || wanted >= pool.Count)
            {
                continue;
            }

            bool displaced = !IsFree(index);
            (pool[index], pool[wanted]) = (pool[wanted], pool[index]);
            touched = Math.Max(touched, wanted + 1);
            if (displaced)
            {
                coinOf[cellOf(pool[wanted])] = wanted;
            }
        }

        return touched;
    }
}
