using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Units;

namespace AgentWars.Core.Movement;

/// <summary>Where one unit can go in one turn.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's one-step destinations for infantry, armor and ships, from a breadth-first walk of the map.</para>
/// <para>When to use: To check a move order, to pick a move, and as the base of route planning.</para>
/// <para>Expected outcome: A sorted list of hexes that includes the unit's own.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OneTurnMoves
{
    /// <summary>Gives the number of hexes a unit moves in one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry 1, armor 2, ships 2. Air and missile units do not change hex by a move order.</para>
    /// <para>When to use: By the walk and by the split of a route into turns.</para>
    /// <para>Expected outcome: The range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int RangeOf(UnitType type) =>
        type switch
        {
            UnitType.Infantry => 1,
            UnitType.Armor or UnitType.Naval => 2,
            _ => 0,
        };

    /// <summary>Lists the hexes that a unit can reach in one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Walks outward from the origin by the rules of the unit's kind. Armor stops on the first hex that ends its move, and a ship that starts on a land seaport moves one hex.</para>
    /// <para>When to use: When a seat gives a move order, and when a commander lists its choices.</para>
    /// <para>Expected outcome: The reachable hexes sorted by cell, with the origin in the list when it is on the map. A ship on a hex that it may not occupy gets an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="origin">The hex where the unit stands.</param>
    /// <param name="range">The hexes the unit may move this turn, from <see cref="MovementPace"/> or <see cref="RangeOf"/>.</param>
    public static ImmutableArray<HexCell> Destinations(MovementGround ground, UnitType type, HexCell origin, int range)
    {
        ArgumentNullException.ThrowIfNull(ground);
        GameLog.Debug("Listing one-turn destinations of {0} from {1}", type, origin);
        return [.. Reach(ground, type, origin, range, ImmutableHashSet<HexCell>.Empty).Select(step => step.Cell).Order()];
    }

    /// <summary>Walks outward for one unit type without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the route search the same reach as a one-turn move.</para>
    /// <para>When to use: By <see cref="Destinations"/> and by movement code that loops.</para>
    /// <para>Expected outcome: The reached hexes in order of discovery, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="origin">The hex where the unit stands.</param>
    /// <param name="range">The hexes the unit may move this turn, from <see cref="MovementPace"/> or <see cref="RangeOf"/>.</param>
    /// <param name="blocked">Hexes that may not be entered.</param>
    internal static ImmutableArray<WalkStep> Reach(MovementGround ground, UnitType type, HexCell origin, int range, ImmutableHashSet<HexCell> blocked)
    {
        switch (type)
        {
            case UnitType.Infantry or UnitType.Armor:
                if (blocked.Contains(origin))
                {
                    return [];
                }

                bool stops = type == UnitType.Armor;
                return MovementWalk.Run(
                    ground.Map,
                    origin,
                    range,
                    new WalkRules(cell => cell == origin || !stops || !ground.Map.Hexes[cell].Traits.EndsArmorMove, (from, to) => LandMovement.CanStep(ground, from, to)),
                    blocked);
            case UnitType.Naval:
                if (!NavalMovement.CanOccupy(ground, origin))
                {
                    return [];
                }

                int cap = NavalMovement.IsLandSeaport(ground, origin) ? Math.Min(range, 1) : range;
                return MovementWalk.Run(
                    ground.Map,
                    origin,
                    cap,
                    new WalkRules(cell => cell == origin || !NavalMovement.IsLandSeaport(ground, cell), (from, to) => NavalMovement.CanStep(ground, from, to)),
                    blocked);
            default:
                return ground.Map.Hexes.ContainsKey(origin) ? [new WalkStep(origin, origin, 0)] : [];
        }
    }
}
