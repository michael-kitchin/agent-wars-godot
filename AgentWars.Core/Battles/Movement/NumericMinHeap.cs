namespace AgentWars.Core.Battles.Movement;

/// <summary>A binary min-heap of payloads ordered by a number, with the reference's tie behavior.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>numericPriorityMinHeap.ts</c>. On equal numbers a pushed entry stays below its parent, and a popped heap moves only for a strictly smaller child, so the order of equal entries matches the reference.</para>
/// <para>When to use: By the battle march searches. Do not replace it with <see cref="PriorityQueue{TElement, TPriority}"/>, whose order of ties differs.</para>
/// <para>Expected outcome: Pop gives the entry with the least number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="T">The payload.</typeparam>
public sealed class NumericMinHeap<T>
{
    /// <summary>The entries in heap order.</summary>
    /// <remarks>
    /// <para>Purpose: The array of the reference's heap.</para>
    /// <para>When to use: By the heap's own methods.</para>
    /// <para>Expected outcome: Each parent has a number at most that of its children.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<(T Payload, double D)> _heap = [];

    /// <summary>Gets the number of entries.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a loop run until the heap is empty.</para>
    /// <para>When to use: In the search loops.</para>
    /// <para>Expected outcome: Zero when nothing is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => _heap.Count;

    /// <summary>Adds an entry.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>pushNumericPriorityMinHeap</c>.</para>
    /// <para>When to use: When a search finds a cheaper way to a state.</para>
    /// <para>Expected outcome: The entry is placed by sifting up while the parent's number is greater.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="payload">The payload.</param>
    /// <param name="d">The number.</param>
    public void Push(T payload, double d)
    {
        _heap.Add((payload, d));
        int i = _heap.Count - 1;
        while (i > 0)
        {
            int parent = (i - 1) >> 1;
            if (_heap[parent].D <= _heap[i].D)
            {
                break;
            }

            (_heap[parent], _heap[i]) = (_heap[i], _heap[parent]);
            i = parent;
        }
    }

    /// <summary>Removes the entry with the least number.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>popNumericPriorityMinHeap</c>.</para>
    /// <para>When to use: At the top of a search loop.</para>
    /// <para>Expected outcome: The entry, or null when the heap is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (T Payload, double D)? Pop()
    {
        if (_heap.Count == 0)
        {
            return null;
        }

        (T Payload, double D) top = _heap[0];
        (T Payload, double D) last = _heap[^1];
        _heap.RemoveAt(_heap.Count - 1);
        if (_heap.Count > 0)
        {
            _heap[0] = last;
            int i = 0;
            while (true)
            {
                int left = (i * 2) + 1;
                int right = left + 1;
                int smallest = i;
                if (left < _heap.Count && _heap[left].D < _heap[smallest].D)
                {
                    smallest = left;
                }

                if (right < _heap.Count && _heap[right].D < _heap[smallest].D)
                {
                    smallest = right;
                }

                if (smallest == i)
                {
                    break;
                }

                (_heap[i], _heap[smallest]) = (_heap[smallest], _heap[i]);
                i = smallest;
            }
        }

        return top;
    }
}
