using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Movement;

/// <summary>One hex that a walk reached.</summary>
/// <remarks>
/// <para>Purpose: Keeps the order of discovery, the hex each one came from and its distance in steps, which the route planner needs to rebuild a path.</para>
/// <para>When to use: Read from <see cref="MovementWalk.Run"/>.</para>
/// <para>Expected outcome: The first step of a walk is its origin, which came from itself at depth 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex that was reached.</param>
/// <param name="From">The hex that it was reached from.</param>
/// <param name="Depth">The number of steps from the origin.</param>
internal readonly record struct WalkStep(HexCell Cell, HexCell From, int Depth);

/// <summary>The breadth-first walk that every movement rule uses.</summary>
/// <remarks>
/// <para>Purpose: Visits hexes in the order the reference does, with neighbors in the order of a distance-1 disk, so that equally short paths are chosen the same way.</para>
/// <para>When to use: By the land and naval one-turn moves and by the route search.</para>
/// <para>Expected outcome: Each reached hex once, with the hex it came from.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MovementWalk
{
    /// <summary>Walks outward from an origin.</summary>
    /// <remarks>
    /// <para>Purpose: Takes one hex at a time from the queue, skips it when it is at the limit or may not be left, and queues each neighbor that is on the map, not blocked, not yet reached and allowed by the step rule.</para>
    /// <para>When to use: By the movement rules, with the rule for their kind of unit.</para>
    /// <para>Expected outcome: The reached hexes in order of discovery, with the origin first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map whose hexes bound the walk.</param>
    /// <param name="origin">The start hex, which must be on the map.</param>
    /// <param name="maxDepth">The most steps to take.</param>
    /// <param name="rules">What may be left and what may be stepped on.</param>
    /// <param name="blocked">Hexes that may not be entered, or null.</param>
    /// <param name="stopAt">A hex at which the walk ends when it is taken from the queue, or null to walk on. The steps found so far do not change, because a hex keeps the first hex it was reached from.</param>
    public static ImmutableArray<WalkStep> Run(GameMap map, HexCell origin, int maxDepth, WalkRules rules, ImmutableHashSet<HexCell>? blocked, HexCell? stopAt = null)
    {
        if (!map.Hexes.ContainsKey(origin))
        {
            return [];
        }

        var steps = new List<WalkStep> { new(origin, origin, 0) };
        var reached = new HashSet<HexCell> { origin };
        for (int index = 0; index < steps.Count; index++)
        {
            WalkStep current = steps[index];
            if (current.Cell == stopAt)
            {
                break;
            }

            if (current.Depth >= maxDepth || !rules.CanLeave(current.Cell))
            {
                continue;
            }

            foreach (HexCell neighbor in HexGrid.DiskCells(current.Cell, 1))
            {
                if (neighbor == current.Cell || !map.Hexes.ContainsKey(neighbor) || blocked?.Contains(neighbor) == true
                    || reached.Contains(neighbor) || !rules.CanStep(current.Cell, neighbor))
                {
                    continue;
                }

                reached.Add(neighbor);
                steps.Add(new WalkStep(neighbor, current.Cell, current.Depth + 1));
            }
        }

        return [.. steps];
    }
}

/// <summary>The two questions that tell a walk where it may go.</summary>
/// <remarks>
/// <para>Purpose: Lets land and naval movement share one walk.</para>
/// <para>When to use: Make one for each walk, from the rules of the unit's kind.</para>
/// <para>Expected outcome: A value that holds two functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CanLeave">Tells whether a reached hex may be walked on from. The origin is always asked too.</param>
/// <param name="CanStep">Tells whether a step between two neighbors is allowed.</param>
internal sealed record WalkRules(Func<HexCell, bool> CanLeave, Func<HexCell, HexCell, bool> CanStep);
