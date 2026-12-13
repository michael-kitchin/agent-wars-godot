using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Movement;

/// <summary>The path that the route planner found, before it is cut into turns.</summary>
/// <remarks>
/// <para>Purpose: Holds the path, the destination that was searched, the warnings, the first turn's length and a refusal when the search stopped early.</para>
/// <para>When to use: Made by <see cref="Land"/> and <see cref="Naval"/>, read by <see cref="RoutePlanner"/>.</para>
/// <para>Expected outcome: An immutable value. An empty path with no problem means no path exists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Destination">The destination after any change toward water.</param>
/// <param name="Path">The path from the origin to the destination, or empty.</param>
/// <param name="Warnings">The warnings of the search.</param>
/// <param name="FirstTurnBudget">The steps of the first turn when they differ from the unit's range, or null.</param>
/// <param name="Problem">A refusal text, or null.</param>
internal sealed record RouteSearch(HexCell Destination, ImmutableArray<HexCell> Path, ImmutableArray<string> Warnings, int? FirstTurnBudget, string? Problem)
{
    /// <summary>The most steps a path may have, which no map reaches.</summary>
    /// <remarks>
    /// <para>Purpose: Route searches have no limit of steps.</para>
    /// <para>When to use: As the depth of a walk.</para>
    /// <para>Expected outcome: A very large number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int NoLimit = int.MaxValue;

    /// <summary>Searches for a land or armor route.</summary>
    /// <remarks>
    /// <para>Purpose: Looks for a path around the avoided hexes first, and if there is none, looks again without avoiding any and adds a warning. The destination is never avoided, and the search ignores the hexes that stop armor, which only the split into turns uses.</para>
    /// <para>When to use: By <see cref="RoutePlanner.Plan"/> for infantry and armor.</para>
    /// <para>Expected outcome: The search, with an empty path when none exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="origin">The start hex.</param>
    /// <param name="destination">The destination hex.</param>
    /// <param name="avoided">The hexes to go around.</param>
    public static RouteSearch Land(MovementGround ground, HexCell origin, HexCell destination, ImmutableHashSet<HexCell> avoided)
    {
        ImmutableHashSet<HexCell> blocked = avoided.Remove(destination);
        ImmutableArray<HexCell> path = FindLand(ground, origin, destination, blocked);
        ImmutableArray<string> warnings = [];
        if (path.IsEmpty && !blocked.IsEmpty)
        {
            path = FindLand(ground, origin, destination, ImmutableHashSet<HexCell>.Empty);
            warnings = path.IsEmpty ? warnings : [RouteMessages.WarningEnemiesNotAvoided];
        }

        return new RouteSearch(destination, path, warnings, null, null);
    }

    /// <summary>Searches for a ship's route.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the start, sends a destination on land to the nearest water that the ship can reach, checks that a ship in a seaport has a way out, searches, and if there is no path searches again toward the nearest reachable water of the destination.</para>
    /// <para>When to use: By <see cref="RoutePlanner.Plan"/> for ships.</para>
    /// <para>Expected outcome: The search, a refusal for a bad start or a trapped ship, or an empty path when none exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="origin">The start hex.</param>
    /// <param name="destination">The destination hex.</param>
    /// <param name="avoided">The hexes to go around.</param>
    public static RouteSearch Naval(MovementGround ground, HexCell origin, HexCell destination, ImmutableHashSet<HexCell> avoided)
    {
        if (!NavalMovement.CanOccupy(ground, origin))
        {
            return new RouteSearch(destination, [], [], null, RouteMessages.NavalStart);
        }

        List<string> warnings = [];
        ImmutableHashSet<HexCell> blocked = avoided;
        bool redirected = false;
        if (!NavalMovement.CanOccupy(ground, destination) && NearestReachableWater(ground, origin, destination, blocked) is HexCell water)
        {
            destination = water;
            redirected = true;
        }

        blocked = blocked.Remove(destination);
        bool fromSeaport = NavalMovement.IsLandSeaport(ground, origin);
        if (fromSeaport && destination != origin && Walk(ground, origin, 1, blocked).Length <= 1)
        {
            return new RouteSearch(destination, [], [], null, RouteMessages.SeaportEgress);
        }

        ImmutableArray<HexCell> path = FindNaval(ground, origin, destination, blocked);
        if (fromSeaport)
        {
            warnings.Add(RouteMessages.WarningSeaportEgress);
        }

        if (redirected)
        {
            warnings.Add(RouteMessages.WarningLandRedirect);
        }

        if (path.IsEmpty && !NavalMovement.IsLandSeaport(ground, destination)
            && NearestReachableWater(ground, origin, destination, blocked) is HexCell fallback && fallback != destination)
        {
            destination = fallback;
            path = FindNaval(ground, origin, destination, blocked);
            if (!path.IsEmpty)
            {
                warnings.Add(RouteMessages.WarningWaterBodyFallback);
            }
        }

        return new RouteSearch(destination, path, [.. warnings], fromSeaport ? 1 : null, null);
    }

    /// <summary>Finds a land path with nothing blocked.</summary>
    /// <remarks>
    /// <para>Purpose: The distance tool measures a path without avoiding anyone, as the reference's <c>getDistanceAndTurns</c> does.</para>
    /// <para>When to use: By the check_distance tool.</para>
    /// <para>Expected outcome: The cells from origin to destination, or an empty array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The movement ground.</param>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The last cell.</param>
    public static ImmutableArray<HexCell> OpenLandPath(MovementGround ground, HexCell origin, HexCell destination) =>
        FindLand(ground, origin, destination, ImmutableHashSet<HexCell>.Empty);

    /// <summary>Finds a naval path with nothing blocked.</summary>
    /// <remarks>
    /// <para>Purpose: The distance tool measures a path without avoiding anyone.</para>
    /// <para>When to use: By the check_distance tool.</para>
    /// <para>Expected outcome: The cells from origin to destination, or an empty array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The movement ground.</param>
    /// <param name="origin">The first cell.</param>
    /// <param name="destination">The last cell.</param>
    public static ImmutableArray<HexCell> OpenNavalPath(MovementGround ground, HexCell origin, HexCell destination) =>
        FindNaval(ground, origin, destination, ImmutableHashSet<HexCell>.Empty);

    /// <summary>Lists every hex a unit could reach by walking, in discovery order.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from the reference's <c>getReachableHexes</c>, which the route tool uses to suggest other destinations. Land walks follow the land rules and armor stops on a hex that ends its move. Water walks follow open water and coast only.</para>
    /// <para>When to use: By the plan_route tool.</para>
    /// <para>Expected outcome: The origin first, then each reached hex. Empty when the origin does not fit the domain or is blocked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The movement ground.</param>
    /// <param name="origin">The first cell.</param>
    /// <param name="water">True for the water domain, false for the land domain.</param>
    /// <param name="armor">True when the unit is armor, which stops on a hex that ends its move.</param>
    /// <param name="blocked">The hexes that cannot be entered.</param>
    public static ImmutableArray<HexCell> ReachableCells(MovementGround ground, HexCell origin, bool water, bool armor, ImmutableHashSet<HexCell> blocked)
    {
        if (blocked.Contains(origin) || !ground.Map.Hexes.ContainsKey(origin) || (water && !NavalMovement.IsOpen(ground, origin)))
        {
            return [];
        }

        WalkRules rules = water
            ? new WalkRules(_ => true, (_, to) => NavalMovement.IsOpen(ground, to))
            : new WalkRules(cell => cell == origin || !armor || !ground.Map.Hexes[cell].Traits.EndsArmorMove, (from, to) => LandMovement.CanStep(ground, from, to));
        return [.. MovementWalk.Run(ground.Map, origin, NoLimit, rules, blocked).Select(step => step.Cell)];
    }

    /// <summary>Finds a land path.</summary>
    /// <remarks>
    /// <para>Purpose: A breadth-first search by the land step rule, which stops when it takes the destination from the queue.</para>
    /// <para>When to use: By <see cref="Land"/>.</para>
    /// <para>Expected outcome: The path with the origin first, or empty when the destination cannot be occupied, is blocked or is not reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="origin">The start hex.</param>
    /// <param name="destination">The destination hex.</param>
    /// <param name="blocked">The hexes that may not be entered.</param>
    /// <summary>Finds a ship's path around blocked hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>findNavalStrategicPath</c> with no one-step limit on a ship that starts on a land seaport. The search stops once it reaches the destination, which changes no path, because a hex's parent is set when it is first reached.</para>
    /// <para>When to use: When lift planning measures a sailing, with the hexes of the other side blocked.</para>
    /// <para>Expected outcome: The path from the origin to the destination, or an empty array when none exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground the ship sails on.</param>
    /// <param name="origin">Where the ship starts.</param>
    /// <param name="destination">Where it sails to.</param>
    /// <param name="blocked">The hexes it may not enter.</param>
    public static ImmutableArray<HexCell> NavalPath(MovementGround ground, HexCell origin, HexCell destination, ImmutableHashSet<HexCell> blocked)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(blocked);
        if (!NavalMovement.CanOccupy(ground, origin))
        {
            return [];
        }

        if (origin == destination)
        {
            return [origin];
        }

        if (!NavalMovement.CanOccupy(ground, destination) || blocked.Contains(destination))
        {
            return [];
        }

        return Rebuild(Walk(ground, origin, NoLimit, blocked, destination), origin, destination);
    }

    private static ImmutableArray<HexCell> FindLand(MovementGround ground, HexCell origin, HexCell destination, ImmutableHashSet<HexCell> blocked)
    {
        if (origin == destination)
        {
            return [origin];
        }

        if (blocked.Contains(origin) || blocked.Contains(destination) || !LandMovement.CanOccupy(ground, destination))
        {
            return [];
        }

        var rules = new WalkRules(_ => true, (from, to) => LandMovement.CanStep(ground, from, to));
        return Rebuild(MovementWalk.Run(ground.Map, origin, NoLimit, rules, blocked, destination), origin, destination);
    }

    /// <summary>Finds a path for a ship.</summary>
    /// <remarks>
    /// <para>Purpose: A breadth-first search by the naval step rule, with no limit of steps. A ship never sails on through a land seaport.</para>
    /// <para>When to use: By <see cref="Naval"/>.</para>
    /// <para>Expected outcome: The path with the origin first, or empty when the destination cannot be occupied, is blocked or is not reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="origin">The start hex.</param>
    /// <param name="destination">The destination hex.</param>
    /// <param name="blocked">The hexes that may not be entered.</param>
    private static ImmutableArray<HexCell> FindNaval(MovementGround ground, HexCell origin, HexCell destination, ImmutableHashSet<HexCell> blocked)
    {
        if (!NavalMovement.CanOccupy(ground, origin))
        {
            return [];
        }

        if (origin == destination)
        {
            return [origin];
        }

        if (!NavalMovement.CanOccupy(ground, destination) || blocked.Contains(destination))
        {
            return [];
        }

        return Rebuild(Walk(ground, origin, NoLimit, blocked), origin, destination);
    }

    /// <summary>Walks outward for a ship.</summary>
    /// <remarks>
    /// <para>Purpose: The naval walk that both the egress check and the path search use.</para>
    /// <para>When to use: By <see cref="Naval"/> and <see cref="FindNaval"/>.</para>
    /// <para>Expected outcome: The reached hexes in order, or none when the origin is not a place for a ship.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="origin">The start hex.</param>
    /// <param name="maxDepth">The most steps to take.</param>
    /// <param name="blocked">The hexes that may not be entered.</param>
    private static ImmutableArray<WalkStep> Walk(MovementGround ground, HexCell origin, int maxDepth, ImmutableHashSet<HexCell> blocked, HexCell? stopAt = null) =>
        NavalMovement.CanOccupy(ground, origin)
            ? MovementWalk.Run(
                ground.Map,
                origin,
                maxDepth,
                new WalkRules(cell => cell == origin || !NavalMovement.IsLandSeaport(ground, cell), (from, to) => NavalMovement.CanStep(ground, from, to)),
                blocked,
                stopAt)
            : [];

    /// <summary>Finds the open hex nearest to a reference hex that the ship can reach.</summary>
    /// <remarks>
    /// <para>Purpose: Walks through open hexes only, with no limit of steps and around the blocked ones, and takes the reached hex with the smallest distance to the reference. Of two equally near hexes the one reached first wins. A hex with no distance is skipped.</para>
    /// <para>When to use: By <see cref="Naval"/>.</para>
    /// <para>Expected outcome: The hex, or null when the origin is not open or no hex has a distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="origin">The ship's hex.</param>
    /// <param name="reference">The hex to get near.</param>
    /// <param name="blocked">The hexes that may not be entered.</param>
    private static HexCell? NearestReachableWater(MovementGround ground, HexCell origin, HexCell reference, ImmutableHashSet<HexCell> blocked)
    {
        if (!NavalMovement.IsOpen(ground, origin) || blocked.Contains(origin))
        {
            return null;
        }

        var rules = new WalkRules(_ => true, (_, to) => NavalMovement.IsOpen(ground, to));
        HexCell? best = null;
        int bestDistance = int.MaxValue;
        foreach (WalkStep step in MovementWalk.Run(ground.Map, origin, NoLimit, rules, blocked))
        {
            if (HexRange.MeasureDistance(reference, step.Cell) is int distance && distance < bestDistance)
            {
                bestDistance = distance;
                best = step.Cell;
            }
        }

        return best;
    }

    /// <summary>Rebuilds a path from the hexes a walk reached.</summary>
    /// <remarks>
    /// <para>Purpose: Follows each hex back to the hex it was reached from.</para>
    /// <para>When to use: By <see cref="FindLand"/> and <see cref="FindNaval"/>.</para>
    /// <para>Expected outcome: The path with the origin first, or empty when the destination was not reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The reached hexes.</param>
    /// <param name="origin">The start hex.</param>
    /// <param name="destination">The destination hex.</param>
    private static ImmutableArray<HexCell> Rebuild(ImmutableArray<WalkStep> steps, HexCell origin, HexCell destination)
    {
        Dictionary<HexCell, HexCell> from = steps.ToDictionary(step => step.Cell, step => step.From);
        if (!from.ContainsKey(destination))
        {
            return [];
        }

        List<HexCell> path = [destination];
        for (HexCell cursor = destination; cursor != origin;)
        {
            cursor = from[cursor];
            path.Add(cursor);
        }

        path.Reverse();
        return [.. path];
    }
}
