using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;

namespace AgentWars.Core.Campaigns;

/// <summary>Measures land steps for the campaign.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>getLandStepDistances</c>: a breadth-first count of the steps a land unit takes over the map's land masses.</para>
/// <para>When to use: When the campaign scores cities, picks a staging hex or builds a plan.</para>
/// <para>Expected outcome: The steps to every hex within the depth.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignLand
{
    /// <summary>Counts the land steps from some hexes to every hex they reach.</summary>
    /// <remarks>
    /// <para>Purpose: Each step goes to a neighbor on the map where <c>LandMovement.CanStep</c> allows it. Origins off the map are ignored.</para>
    /// <para>When to use: For the force, a target or a city.</para>
    /// <para>Expected outcome: A map from hex to steps, with 0 for the origins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="origins">The hexes to start from.</param>
    /// <param name="maxDepth">The most steps to count.</param>
    public static Dictionary<HexCell, int> Steps(GameMap map, IEnumerable<HexCell> origins, int maxDepth)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(origins);
        var ground = new MovementGround(map, new Dictionary<HexCell, HexInfrastructure>());
        Dictionary<HexCell, int> steps = [];
        List<HexCell> queue = [];
        foreach (HexCell origin in origins)
        {
            if (map.Hexes.ContainsKey(origin) && steps.TryAdd(origin, 0))
            {
                queue.Add(origin);
            }
        }

        for (int index = 0; index < queue.Count; index++)
        {
            HexCell current = queue[index];
            int depth = steps[current];
            if (depth >= maxDepth)
            {
                continue;
            }

            foreach (HexCell neighbor in HexGrid.Disk(current, 1))
            {
                if (neighbor != current && !steps.ContainsKey(neighbor) && map.Hexes.ContainsKey(neighbor) && LandMovement.CanStep(ground, current, neighbor))
                {
                    steps[neighbor] = depth + 1;
                    queue.Add(neighbor);
                }
            }
        }

        return steps;
    }
}
