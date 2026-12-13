using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The length of a march or a voyage in hexes and in turns.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>getPathDistanceAndTurns</c> of the reference's assessment. A unit with no steps each turn has no finite turn count.</para>
/// <para>When to use: By the unit assessment, in a game with fog of war.</para>
/// <para>Expected outcome: The distance and the turns, or null when no route exists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PathMeasure
{
    /// <summary>Measures a route.</summary>
    /// <remarks>
    /// <para>Purpose: A naval unit sails and every other type walks the land rules, which is what the reference does for air units too.</para>
    /// <para>When to use: For each pair of units the assessment looks at.</para>
    /// <para>Expected outcome: Hexes and turns. The turns are infinite when the budget is 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground the seat knows.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="from">The first hex.</param>
    /// <param name="to">The last hex.</param>
    /// <param name="budget">The steps of one turn.</param>
    public static (int Distance, double Turns)? Measure(MovementGround ground, UnitType type, HexCell from, HexCell to, int budget)
    {
        ArgumentNullException.ThrowIfNull(ground);
        GameLog.Trace("Measuring a route of {0} from {1} to {2}", type, from, to);
        if (type == UnitType.Naval)
        {
            ImmutableArray<HexCell> voyage = RouteSearch.OpenNavalPath(ground, from, to);
            if (voyage.IsEmpty)
            {
                return null;
            }

            int steps = Math.Max(0, voyage.Length - 1);
            return (steps, DistanceTool.NavalTurns(steps, budget, NavalMovement.IsLandSeaport(ground, from)));
        }

        ImmutableArray<HexCell> path = RouteSearch.OpenLandPath(ground, from, to);
        if (path.IsEmpty)
        {
            return null;
        }

        int distance = path.Length - 1;
        if (distance <= 0)
        {
            return (0, 0);
        }

        return (distance, budget > 0 ? RoutePlanner.TurnEnds(ground, type, path, null, budget).Length : double.PositiveInfinity);
    }
}
