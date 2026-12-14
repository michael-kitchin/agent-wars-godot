using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Movement;

/// <summary>Plans a route over several turns.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's route planning for infantry, armor and ships: a shortest path by the one-turn rules, split into turns by the unit's range.</para>
/// <para>When to use: When a seat sets a march and when a commander plans one.</para>
/// <para>Expected outcome: A <see cref="Route"/>, or the reason that there is none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RoutePlanner
{
    /// <summary>Plans the route for one request.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the path for the unit's kind, changes a ship's destination toward water when it has to, and cuts the path into turns. Armor ends a turn on a hex that stops it, and a ship on a land seaport spends its first turn on one hex. A route has no turn limit.</para>
    /// <para>When to use: Once for each route.</para>
    /// <para>Expected outcome: A route with the cells, turn ends and warnings, or a refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="request">The route to plan.</param>
    public static RouteResult Plan(MovementGround ground, RouteRequest request)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(request);
        GameLog.Debug("Planning a {0} route from {1} to {2}", request.Type, request.Origin, request.Destination);
        if (request.Type is not (UnitType.Infantry or UnitType.Armor or UnitType.Naval))
        {
            return new RouteResult(null, RouteMessages.NoRoutesForType);
        }

        if (!ground.Map.Hexes.ContainsKey(request.Origin) || !ground.Map.Hexes.ContainsKey(request.Destination))
        {
            return new RouteResult(null, RouteMessages.OffMap);
        }

        ImmutableHashSet<HexCell> avoided = request.Avoided.Remove(request.Origin);
        RouteSearch search = request.Type == UnitType.Naval
            ? RouteSearch.Naval(ground, request.Origin, request.Destination, avoided)
            : RouteSearch.Land(ground, request.Origin, request.Destination, avoided);
        if (search.Problem is not null)
        {
            return new RouteResult(null, search.Problem);
        }

        if (request.Origin == search.Destination)
        {
            string warning = search.Warnings.Contains(RouteMessages.WarningLandRedirect, StringComparer.Ordinal)
                ? RouteMessages.WarningAlreadyAtRedirectedHex
                : RouteMessages.WarningAlreadyThere;
            return new RouteResult(new Route(search.Destination, [], [], [warning]), null);
        }

        if (search.Path.IsDefaultOrEmpty)
        {
            return new RouteResult(null, RouteMessages.NoPath + NoPathHint(ground, request.Type, search.Destination));
        }

        ImmutableArray<HexCell> ends = TurnEnds(ground, request.Type, search.Path, search.FirstTurnBudget, request.Range);
        return new RouteResult(new Route(search.Destination, search.Path, ends, search.Warnings), null);
    }

    /// <summary>Cuts a path into turns.</summary>
    /// <remarks>
    /// <para>Purpose: Each turn spends up to the unit's range in steps from the hex where the last one ended, and armor ends a turn on entering a hex that stops it.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The hex where each turn ends, in order. A path of one cell has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="path">The path, origin first.</param>
    /// <param name="firstTurnBudget">The steps of the first turn, or null for the unit's range.</param>
    /// <param name="budget">The steps of every other turn, which is the unit's range this turn.</param>
    internal static ImmutableArray<HexCell> TurnEnds(MovementGround ground, UnitType type, ImmutableArray<HexCell> path, int? firstTurnBudget, int budget)
    {
        ImmutableArray<HexCell>.Builder ends = ImmutableArray.CreateBuilder<HexCell>();
        int index = 0;
        while (index < path.Length - 1)
        {
            int turnBudget = ends.Count == 0 ? firstTurnBudget ?? budget : budget;
            int spent = 0;
            while (index + 1 < path.Length && spent < turnBudget)
            {
                index++;
                spent++;
                if (type == UnitType.Armor && ground.Map.Hexes[path[index]].Traits.EndsArmorMove)
                {
                    break;
                }
            }

            ends.Add(path[index]);
        }

        return ends.ToImmutable();
    }

    /// <summary>Gives the hint that follows a refusal when no path exists.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a land unit whether its destination has a land mass at all, and a ship whether the destination is land or another water body.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: A text with a leading space, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="destination">The destination that was searched.</param>
    private static string NoPathHint(MovementGround ground, UnitType type, HexCell destination)
    {
        if (type != UnitType.Naval)
        {
            return LandMovement.CanOccupy(ground, destination) ? RouteMessages.HintDifferentLandMass : RouteMessages.HintNoLandMass;
        }

        return ground.Map.Hexes[destination].Terrain switch
        {
            TerrainKind.Water or TerrainKind.Coastal => RouteMessages.HintOtherWaterBody,
            TerrainKind.Wetlands => string.Empty,
            _ => RouteMessages.HintDestinationLand,
        };
    }
}
