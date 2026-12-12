using System.Collections.Immutable;

namespace AgentWars.Core.Geometry;

/// <summary>A breadth-first search outward from one cell, which answers distance and path questions for cells that H3 cannot measure.</summary>
/// <remarks>
/// <para>Purpose: H3 cannot measure a pair of cells that are far apart on the icosahedron, and on the global map that is most pairs. One search from an origin answers distance, path and range for every destination. It visits each cell's disk of distance 1 in the order <see cref="HexGrid"/> returns it, and records the parent and depth at the first visit, as the reference's fallback does.</para>
/// <para>When to use: Through <see cref="HexSearchCache"/>. The search goes only as far as the destination it was asked for, and resumes from there on a later question, because a cell keeps its first parent and depth. A full search to depth 64 finds 10,000 to 12,500 cells and takes about 25 ms.</para>
/// <para>Expected outcome: The search ends for good when the next cell in its queue is at depth 64, which is the reference's <c>PATH_FALLBACK_MAX_DEPTH</c>, or when the queue is empty. Its own lock covers every read and every step, so threads can share it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HexSearch
{
    /// <summary>The depth at which the search stops.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's <c>PATH_FALLBACK_MAX_DEPTH</c>.</para>
    /// <para>When to use: By <see cref="Advance"/> and by <see cref="HexRange"/>.</para>
    /// <para>Expected outcome: 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const int MaxDepth = 64;

    /// <summary>Guards every field below.</summary>
    /// <remarks>
    /// <para>Purpose: Lets several threads share one search.</para>
    /// <para>When to use: Around each read and each step. Never take another lock inside it.</para>
    /// <para>Expected outcome: One thread at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _lock = new();

    /// <summary>The parent and depth of each cell found so far.</summary>
    /// <remarks>
    /// <para>Purpose: Answers distance and rebuilds paths. The origin has no parent.</para>
    /// <para>When to use: Under <see cref="_lock"/>.</para>
    /// <para>Expected outcome: Each cell appears once, with its first parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<HexCell, (HexCell? Parent, int Depth)> _found = [];

    /// <summary>The cells in the order they were found.</summary>
    /// <remarks>
    /// <para>Purpose: The breadth-first queue, which also keeps the search's place.</para>
    /// <para>When to use: Under <see cref="_lock"/>.</para>
    /// <para>Expected outcome: Depths never decrease along the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<HexCell> _queue = [];

    /// <summary>The index in <see cref="_queue"/> of the next cell to expand.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a later question resume where the last one stopped.</para>
    /// <para>When to use: Under <see cref="_lock"/>.</para>
    /// <para>Expected outcome: At most the queue length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _next;

    /// <summary>Whether the search has ended for good.</summary>
    /// <remarks>
    /// <para>Purpose: Stops repeated questions about unreachable cells from doing more work.</para>
    /// <para>When to use: Under <see cref="_lock"/>.</para>
    /// <para>Expected outcome: True once the queue reached depth 64 or ran out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _exhausted;

    /// <summary>The number of cells found, readable without the lock.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the cache add up its budget without waiting for a search that is working.</para>
    /// <para>When to use: Read it through <see cref="CellCount"/>.</para>
    /// <para>Expected outcome: The size of <see cref="_found"/> at some recent moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private volatile int _cellCount;

    /// <summary>Starts a search at an origin.</summary>
    /// <remarks>
    /// <para>Purpose: Records the origin at depth 0.</para>
    /// <para>When to use: By the cache, once for each origin.</para>
    /// <para>Expected outcome: A search that has found only the origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The cell the search starts from.</param>
    internal HexSearch(HexCell origin)
    {
        Origin = origin;
        _found[origin] = (null, 0);
        _queue.Add(origin);
        _cellCount = 1;
    }

    /// <summary>The cell the search started from.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a cache key and a test name the search.</para>
    /// <para>When to use: When the origin is needed.</para>
    /// <para>Expected outcome: The origin given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal HexCell Origin { get; }

    /// <summary>How many cells the search has found so far.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the cache stay inside its cell budget.</para>
    /// <para>When to use: From the cache, which must not wait for the search's lock.</para>
    /// <para>Expected outcome: One or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal int CellCount => _cellCount;

    /// <summary>Finds how many steps a destination is from the origin.</summary>
    /// <remarks>
    /// <para>Purpose: Answers a distance by searching outward until the destination turns up.</para>
    /// <para>When to use: When H3 cannot measure the pair.</para>
    /// <para>Expected outcome: The depth, or null when the destination is deeper than 64 or unreachable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="destination">The cell to find.</param>
    internal int? DistanceTo(HexCell destination)
    {
        lock (_lock)
        {
            Advance(destination);
            return _found.TryGetValue(destination, out (HexCell? Parent, int Depth) entry) ? entry.Depth : null;
        }
    }

    /// <summary>Rebuilds the path from the origin to a destination.</summary>
    /// <remarks>
    /// <para>Purpose: Follows first parents back from the destination, which gives the reference's fallback path.</para>
    /// <para>When to use: When H3 cannot draw a straight line between the pair.</para>
    /// <para>Expected outcome: The origin first and the destination last, or null when the search did not find it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="destination">The cell to reach.</param>
    internal ImmutableArray<HexCell>? PathTo(HexCell destination)
    {
        lock (_lock)
        {
            Advance(destination);
            if (!_found.ContainsKey(destination))
            {
                return null;
            }

            List<HexCell> reversed = [];
            for (HexCell? cell = destination; cell is not null; cell = _found[cell.Value].Parent)
            {
                reversed.Add(cell.Value);
            }

            reversed.Reverse();
            return [.. reversed];
        }
    }

    /// <summary>Expands cells until the destination is found or the search ends.</summary>
    /// <remarks>
    /// <para>Purpose: Does the work of the search, one whole disk at a time, so that the state after a stop is the same as in a full search.</para>
    /// <para>When to use: Under <see cref="_lock"/>, before a read.</para>
    /// <para>Expected outcome: The destination is in <see cref="_found"/> if it is within depth 64 and reachable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="destination">The cell being looked for.</param>
    private void Advance(HexCell destination)
    {
        while (!_exhausted && !_found.ContainsKey(destination))
        {
            if (_next >= _queue.Count)
            {
                _exhausted = true;
                return;
            }

            HexCell current = _queue[_next];
            int depth = _found[current].Depth;
            if (depth >= MaxDepth)
            {
                _exhausted = true;
                return;
            }

            _next++;
            foreach (HexCell neighbor in HexGrid.DiskCells(current, 1))
            {
                if (_found.TryAdd(neighbor, (current, depth + 1)))
                {
                    _queue.Add(neighbor);
                }
            }

            _cellCount = _found.Count;
        }
    }
}
