namespace AgentWars.Presentation.Board;

/// <summary>Chooses which built groups of a hex are drawn as heaps for a number of lost cities.</summary>
/// <remarks>
/// <para>Purpose: The share of heaps among a hex's merged groups follows the share of its blocks that are lost. Losses are replayed from the first in their fixed order, and a heap never turns back into a block, so the answer depends only on the hex, the step and the number of losses, and only grows with it.</para>
/// <para>When to use: By <see cref="MergedCities"/>.</para>
/// <para>Expected outcome: A group whose blocks are all lost is a heap, and a group that lost none is a block.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MergedRubble
{
    /// <summary>Gives the built groups that are heaps.</summary>
    /// <remarks>
    /// <para>Purpose: Each lost block square adds to its group. A group that is then wholly lost becomes a heap. Otherwise, while there are fewer heaps than the lost share of the groups, rounded down, the group with the largest lost share becomes one.</para>
    /// <para>When to use: When the losses of a hex change.</para>
    /// <para>Expected outcome: One flag for each group.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="squares">The block squares of the built groups in the order that they are lost, each with the place of its cell in the hex's loss order and the number of its group.</param>
    /// <param name="ties">One number for each group; of groups with the same lost share, the lower number becomes a heap first.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public static bool[] Heaps(IReadOnlyList<(int Place, int Group)> squares, IReadOnlyList<double> ties, int lost)
    {
        ArgumentNullException.ThrowIfNull(squares);
        ArgumentNullException.ThrowIfNull(ties);
        int groups = ties.Count;
        int[] total = new int[groups];
        foreach ((int _, int group) in squares)
        {
            total[group]++;
        }

        int[] gone = new int[groups];
        bool[] heap = new bool[groups];
        (long squaresGone, int heaps) = (0, 0);
        foreach ((int place, int group) in squares)
        {
            if (place >= lost)
            {
                break;
            }

            gone[group]++;
            squaresGone++;
            if (gone[group] == total[group] && !heap[group])
            {
                heap[group] = true;
                heaps++;
            }
            else if (heaps < squaresGone * groups / squares.Count)
            {
                int best = -1;
                for (int other = 0; other < groups; other++)
                {
                    if (heap[other] || gone[other] == 0)
                    {
                        continue;
                    }

                    // Shares are compared by cross-multiplying, which keeps to whole numbers.
                    long more = best < 0 ? 1 : ((long)gone[other] * total[best]) - ((long)gone[best] * total[other]);
                    if (more > 0 || (more == 0 && ties[other] < ties[best]))
                    {
                        best = other;
                    }
                }

                if (best >= 0)
                {
                    heap[best] = true;
                    heaps++;
                }
            }
        }

        return heap;
    }
}
