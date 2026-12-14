using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Orders;

/// <summary>Finds the chain of airports along which an air unit ferries.</summary>
/// <remarks>
/// <para>Purpose: A ferry hops between airports of its owner, each hop within the ferry range at the hop's destination, which snow can shorten.</para>
/// <para>When to use: When a ferry order is checked and when it is carried out.</para>
/// <para>Expected outcome: The path with both ends, or the reference's reason.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map, state or unit.</para>
/// </remarks>
public static class FerryRoutes
{
    /// <summary>The refusal when the destination has no intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: The destination needs an airport and may not be a Neutral border hex.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DestinationNotIntact = "Destination airport is not intact";

    /// <summary>The refusal when the owner does not control the destination.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry lands only at the owner's airports.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DestinationNotOwned = "Destination airport must be controlled by unit owner";

    /// <summary>The refusal when no chain of airports reaches the destination.</summary>
    /// <remarks>
    /// <para>Purpose: Every hop must stay within the ferry range.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoChain = "No chain of your airports stays within ferry range.";

    /// <summary>The refusal when the unit is already at the destination.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry must go somewhere.</para>
    /// <para>When to use: By <see cref="AirRules"/> and <see cref="Find"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AlreadyBased = "Air unit is already based at that airport";

    /// <summary>Finds the route of a ferry.</summary>
    /// <remarks>
    /// <para>Purpose: A breadth-first search over the owner's airports, visiting neighbors in hex order. The origin starts the search even if it is not one of them.</para>
    /// <para>When to use: When a ferry is checked, and again when it is carried out.</para>
    /// <para>Expected outcome: A route whose path starts at the unit's hex and ends at the destination, or a reason. With a view, the destination's airport is judged by what the seat knows.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map, state or unit.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The air unit.</param>
    /// <param name="destination">The destination hex.</param>
    /// <param name="view">The seat's perspective, or null for the true state.</param>
    public static FerryRoute Find(GameMap map, MatchState state, MatchUnit unit, HexCell destination, SeatPerspective? view = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        GameLog.Debug("Finding the ferry route of {0} to {1}", unit.Id, destination);
        if (unit.Cell == destination)
        {
            return FerryRoute.Refused(AlreadyBased);
        }

        bool border = map.Hexes.TryGetValue(destination, out StrategicHex? target) && target.Role == HexRole.NeutralBorder;
        if (border || OrderTargets.Counts(map, state, view, destination).Airports <= 0)
        {
            return FerryRoute.Refused(DestinationNotIntact);
        }

        if (!state.Control.TryGetValue(destination, out Owner controller) || controller != unit.Owner)
        {
            return FerryRoute.Refused(DestinationNotOwned);
        }

        ImmutableArray<HexCell> usable =
        [
            .. state.Infrastructure
                .Where(pair => pair.Value.Airports > 0 && state.Control.TryGetValue(pair.Key, out Owner owner) && owner == unit.Owner)
                .Where(pair => !(map.Hexes.TryGetValue(pair.Key, out StrategicHex? hex) && hex.Role == HexRole.NeutralBorder))
                .Select(pair => pair.Key)
                .Order(),
        ];
        int startMonth = state.Settings.Bonuses.StartMonth;
        ImmutableArray<WeatherState> tags = WeatherRules.TagsFor(map, unit.Origin.StrategicCell);
        Dictionary<HexCell, HexCell> previous = [];
        HashSet<HexCell> seen = [unit.Cell];
        Queue<HexCell> queue = new([unit.Cell]);
        while (queue.Count > 0)
        {
            HexCell current = queue.Dequeue();
            foreach (HexCell next in usable.Where(hex => hex != current && !seen.Contains(hex) && HopAllowed(map, state, tags, current, hex, startMonth)))
            {
                seen.Add(next);
                previous[next] = current;
                if (next == destination)
                {
                    return FerryRoute.Found(PathFrom(previous, unit.Cell, next));
                }

                queue.Enqueue(next);
            }
        }

        return FerryRoute.Refused(NoChain);
    }

    /// <summary>Lists every airport an air unit could ferry to through a chain of its owner's airports.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>findReachableAirportFerryDestinations</c>. It walks the same hops as <see cref="Find"/>, with the hop range of the weather at the airport it hops to, and ignores damage, because the caller passes only airports the owner holds.</para>
    /// <para>When to use: When an air operation looks for the airports a transport aircraft could launch from.</para>
    /// <para>Expected outcome: The airports other than the aircraft's own hex that the chain reaches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The air unit.</param>
    /// <param name="airports">The airports the owner holds, in any order.</param>
    public static ImmutableHashSet<HexCell> Reachable(GameMap map, MatchState state, MatchUnit unit, IEnumerable<HexCell> airports)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(airports);
        GameLog.Debug("Finding the airports {0} can ferry to", unit.Id);
        HexCell[] usable = [.. airports.Where(hex => !(map.Hexes.TryGetValue(hex, out StrategicHex? strategic) && strategic.Role == HexRole.NeutralBorder))];
        int startMonth = state.Settings.Bonuses.StartMonth;
        ImmutableArray<WeatherState> tags = WeatherRules.TagsFor(map, unit.Origin.StrategicCell);
        HashSet<HexCell> seen = [unit.Cell];
        Queue<HexCell> queue = new([unit.Cell]);
        while (queue.Count > 0)
        {
            HexCell current = queue.Dequeue();
            foreach (HexCell next in usable.Where(hex => hex != current && !seen.Contains(hex) && HopAllowed(map, state, tags, current, hex, startMonth)))
            {
                seen.Add(next);
                queue.Enqueue(next);
            }
        }

        seen.Remove(unit.Cell);
        return [.. seen];
    }

    /// <summary>Tells whether one hop is within the ferry range at its destination.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the measured grid distance, which must be from 1 to the range, and falls back to a range test where none is measured.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: True when the hop may be flown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="tags">The weather tags of the unit.</param>
    /// <param name="from">The hop's start.</param>
    /// <param name="to">The hop's end.</param>
    /// <param name="startMonth">The month the match started in.</param>
    private static bool HopAllowed(GameMap map, MatchState state, ImmutableArray<WeatherState> tags, HexCell from, HexCell to, int startMonth)
    {
        WeatherState weather = WeatherRules.StateAt(map, to, state.TurnNumber, startMonth);
        int range = WeatherRules.FerryHopRange(weather, tags, state.Settings.Bonuses.Weather);
        return HexLines.Distance(from, to) is int distance ? distance > 0 && distance <= range : HexRange.IsWithin(from, to, range);
    }

    /// <summary>Walks the previous links back from the destination.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the path with both ends.</para>
    /// <para>When to use: By <see cref="Find"/> once the destination is reached.</para>
    /// <para>Expected outcome: The path from the origin to the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">Each reached hex and the hex it was reached from.</param>
    /// <param name="origin">The start.</param>
    /// <param name="destination">The end.</param>
    private static ImmutableArray<HexCell> PathFrom(Dictionary<HexCell, HexCell> previous, HexCell origin, HexCell destination)
    {
        List<HexCell> reversed = [destination];
        HexCell cursor = destination;
        while (cursor != origin && previous.TryGetValue(cursor, out HexCell prior))
        {
            reversed.Add(prior);
            cursor = prior;
        }

        reversed.Reverse();
        return [.. reversed];
    }
}
