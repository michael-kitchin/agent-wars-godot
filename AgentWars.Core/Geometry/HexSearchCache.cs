using System.Collections.Immutable;

namespace AgentWars.Core.Geometry;

/// <summary>Keeps the most recent searches, one for each origin, inside a budget.</summary>
/// <remarks>
/// <para>Purpose: Regional maps ask from hundreds of origins, and each search can find 12,000 cells, so the cache drops the oldest searches when it holds too many origins or cells. It always keeps the newest, and adds up the cell counts after each question, because a search grows after it is added.</para>
/// <para>When to use: Through <see cref="HexRange"/>, which holds the one shared cache. Tests build their own with small limits.</para>
/// <para>Expected outcome: Answers never depend on what was dropped, because a dropped search is simply started again. A thread that still holds a dropped search can finish with it safely. The cache's lock is never taken inside a search.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HexSearchCache
{
    /// <summary>Guards the dictionary and the order queue.</summary>
    /// <remarks>
    /// <para>Purpose: Lets threads find, add and drop searches safely.</para>
    /// <para>When to use: Around the dictionary and queue only. Searches are asked outside it.</para>
    /// <para>Expected outcome: One thread at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _lock = new();

    /// <summary>The searches by origin.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the search for an origin.</para>
    /// <para>When to use: Under <see cref="_lock"/>.</para>
    /// <para>Expected outcome: One search for each origin held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<HexCell, HexSearch> _searches = [];

    /// <summary>The origins from the oldest to the newest.</summary>
    /// <remarks>
    /// <para>Purpose: Says which search to drop first.</para>
    /// <para>When to use: Under <see cref="_lock"/>.</para>
    /// <para>Expected outcome: Holds the same origins as <see cref="_searches"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Queue<HexCell> _order = new();

    /// <summary>The most origins to hold.</summary>
    /// <remarks>
    /// <para>Purpose: One budget of the cache.</para>
    /// <para>When to use: By <see cref="Trim"/>.</para>
    /// <para>Expected outcome: The constructor argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _maxOrigins;

    /// <summary>The most cells to hold across all searches.</summary>
    /// <remarks>
    /// <para>Purpose: The other budget of the cache.</para>
    /// <para>When to use: By <see cref="Trim"/>.</para>
    /// <para>Expected outcome: The constructor argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _maxCells;

    /// <summary>Makes an empty cache.</summary>
    /// <remarks>
    /// <para>Purpose: Takes both limits as parameters, so a test can use small ones.</para>
    /// <para>When to use: Once for the shared cache, and in tests.</para>
    /// <para>Expected outcome: A cache with no searches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maxOrigins">The most origins to hold, at least 1.</param>
    /// <param name="maxCells">The most cells to hold, at least 1.</param>
    internal HexSearchCache(int maxOrigins, int maxCells)
    {
        _maxOrigins = maxOrigins;
        _maxCells = maxCells;
    }

    /// <summary>How many origins the cache holds now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests see that eviction happens.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: At most the origin limit once a question is answered, unless only one search is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal int OriginCount
    {
        get
        {
            lock (_lock)
            {
                return _searches.Count;
            }
        }
    }

    /// <summary>Asks the origin's search for a distance.</summary>
    /// <remarks>
    /// <para>Purpose: Answers a distance and then trims the cache.</para>
    /// <para>When to use: When H3 cannot measure the pair.</para>
    /// <para>Expected outcome: The distance, or null when the destination is deeper than 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin cell.</param>
    /// <param name="destination">The destination cell.</param>
    internal int? Distance(HexCell origin, HexCell destination)
    {
        int? distance = Find(origin).DistanceTo(destination);
        Trim();
        return distance;
    }

    /// <summary>Asks the origin's search whether a destination is in range.</summary>
    /// <remarks>
    /// <para>Purpose: Answers a range check and then trims the cache.</para>
    /// <para>When to use: When H3 cannot measure the pair.</para>
    /// <para>Expected outcome: True when the destination is at most that many steps away.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin cell.</param>
    /// <param name="destination">The destination cell.</param>
    /// <param name="maxRange">The largest number of steps.</param>
    internal bool IsWithin(HexCell origin, HexCell destination, int maxRange)
    {
        bool isWithin = Find(origin).IsWithin(destination, maxRange);
        Trim();
        return isWithin;
    }

    /// <summary>Asks the origin's search for a path.</summary>
    /// <remarks>
    /// <para>Purpose: Answers a path and then trims the cache.</para>
    /// <para>When to use: When H3 cannot draw a straight line between the pair.</para>
    /// <para>Expected outcome: The path, or null when the destination is deeper than 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin cell.</param>
    /// <param name="destination">The destination cell.</param>
    internal ImmutableArray<HexCell>? Path(HexCell origin, HexCell destination)
    {
        ImmutableArray<HexCell>? path = Find(origin).PathTo(destination);
        Trim();
        return path;
    }

    /// <summary>Finds the search for an origin, or adds one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one search for each origin.</para>
    /// <para>When to use: Before a question.</para>
    /// <para>Expected outcome: The search, which the caller asks outside the cache's lock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin cell.</param>
    private HexSearch Find(HexCell origin)
    {
        lock (_lock)
        {
            if (!_searches.TryGetValue(origin, out HexSearch? search))
            {
                search = new HexSearch(origin);
                _searches[origin] = search;
                _order.Enqueue(origin);
            }

            return search;
        }
    }

    /// <summary>Drops the oldest searches while the cache is over a limit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps memory bounded. It adds up the cell counts here, because a search grows after it is added, and it always keeps the newest search.</para>
    /// <para>When to use: After each question.</para>
    /// <para>Expected outcome: At most the limits, or a single search.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Trim()
    {
        lock (_lock)
        {
            int total = _searches.Values.Sum(search => search.CellCount);
            while (_order.Count > 1 && (_searches.Count > _maxOrigins || total > _maxCells))
            {
                HexCell oldest = _order.Dequeue();
                total -= _searches[oldest].CellCount;
                _searches.Remove(oldest);
            }
        }
    }
}
