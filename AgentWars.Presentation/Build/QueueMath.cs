using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Build;

/// <summary>The cost and the length of a queue.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sumQueuedProductionCost</c> and <c>estimateTurnsToCompleteQueuedProduction</c> with the production step of <c>applyProduction</c>, which the popup shows as "Queue: points / turns".</para>
/// <para>When to use: When a popup writes its Queue line.</para>
/// <para>Expected outcome: The same numbers as the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class QueueMath
{
    /// <summary>The most turns the estimate counts before it gives up.</summary>
    private const int MaxTurns = 1_000_000;

    /// <summary>Adds up the cost of every row.</summary>
    /// <remarks>
    /// <para>Purpose: The first number of the Queue line.</para>
    /// <para>When to use: When the popup is drawn.</para>
    /// <para>Expected outcome: Each row's item cost times its count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The map's rules.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="queue">The rows.</param>
    public static int TotalCost(MapRules rules, MatchSettings settings, ImmutableArray<QueueEntry> queue) =>
        queue.Sum(entry => BuildRules.ItemCost(rules, settings, entry.Item) * Math.Max(0, entry.Count));

    /// <summary>Counts the turns that a queue takes to finish.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the production step turn by turn from the stored points and the hex's capacity.</para>
    /// <para>When to use: When the popup is drawn with at least one row.</para>
    /// <para>Expected outcome: 0 for an empty queue, null when it can never finish, else the number of turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The map's rules.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="queue">The rows.</param>
    /// <param name="stored">The points stored.</param>
    /// <param name="capacity">The points added each turn.</param>
    public static int? Turns(MapRules rules, MatchSettings settings, ImmutableArray<QueueEntry> queue, int stored, int capacity)
    {
        List<int> counts = [.. queue.Select(entry => Math.Max(0, entry.Count))];
        int[] costs = [.. queue.Select(entry => BuildRules.ItemCost(rules, settings, entry.Item))];
        int points = Math.Max(0, stored);
        int cap = Math.Max(0, capacity);
        if (counts.Sum() == 0)
        {
            return 0;
        }

        if (cap < 1)
        {
            return null;
        }

        int turns = 0;
        while (counts.Sum() > 0)
        {
            (int Before, int Total) before = (points, counts.Sum());
            points += cap;
            int index = 0;
            while (index < counts.Count)
            {
                int cost = costs[index];
                if (cost <= 0 || points < cost)
                {
                    break;
                }

                int built = Math.Min(points / cost, counts[index]);
                if (built <= 0)
                {
                    break;
                }

                points -= built * cost;
                counts[index] -= built;
                if (counts[index] <= 0)
                {
                    counts.RemoveAt(index);
                    costs = [.. costs[..index], .. costs[(index + 1)..]];
                    continue;
                }

                index++;
            }

            turns++;
            if ((points, counts.Sum()) == before || turns > MaxTurns)
            {
                return null;
            }
        }

        return turns;
    }
}
