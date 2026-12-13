using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>The scripted plan that stands in for a player or a model.</summary>
/// <remarks>
/// <para>Purpose: Gives the console program, the scripted AI seats and the scripted human clients one shared way to play, so a match with no real players still does something a view can show. It marches infantry toward the nearest hex the seat does not control, keeps one hex building, and fires with armor, ships, air units and missiles through <see cref="ScriptedFire"/>.</para>
/// <para>When to use: Through <see cref="ScriptedCommander"/> for an AI seat, or by a client that plays for a human seat.</para>
/// <para>Expected outcome: A plan that reads only the view and the map and that is mostly legal. The host still checks every row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ScriptedPlay
{
    /// <summary>The most hexes the search for an uncontrolled hex looks at for one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the cost of a plan on a large map, where a unit deep in its own land has far to look.</para>
    /// <para>When to use: By the search of each unit.</para>
    /// <para>Expected outcome: 400 hexes, enough to leave any home region.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int SearchLimit = 400;

    /// <summary>Chooses the plan of one seat for the view's turn.</summary>
    /// <remarks>
    /// <para>Purpose: Moves each infantry unit one step toward the nearest hex its seat does not control, sets keep-building on the first hex that has a queue without it, and adds the fire of the scripted seat.</para>
    /// <para>When to use: Once for each seat each turn, before the seat is Ready.</para>
    /// <para>Expected outcome: A plan with at most one order of a kind for each unit. A seat that is out gets an empty plan.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The match's map.</param>
    /// <exception cref="ArgumentNullException">The view or the map is null.</exception>
    public static CommanderPlan Plan(MatchView view, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Scripted play for {0} on turn {1}", view.Seat, view.TurnNumber);
        if (view.Seats.Any(seat => seat.Id == view.Seat && seat.Knockout is not null) || view.Phase != MatchPhase.Planning)
        {
            return CommanderPlan.Empty;
        }

        var ground = new MovementGround(map, new Dictionary<HexCell, HexInfrastructure>());
        Owner viewer = Owner.Of(view.Seat);
        HashSet<HexCell> held = [.. view.Controllers.Where(control => control.Owner == viewer).Select(control => control.Cell)];
        ImmutableArray<UnitMove> moves = [.. view.Own.Units
            .Where(unit => unit.Id.Type == UnitType.Infantry && unit.Carrier is null)
            .Select(unit => StepToward(ground, held, unit.Cell, unit.Id))
            .OfType<UnitMove>()];
        HexBuildPlan? building = view.Own.Queues.FirstOrDefault(plan => !plan.Queue.IsDefaultOrEmpty && plan.KeepBuilding is null);
        ImmutableArray<SeatEdit> edits = building is null ? [] : [new KeepBuildingEdit(building.Cell, true)];
        return new CommanderPlan(edits, ScriptedFire.Plan(view, map) with { Moves = moves });
    }

    /// <summary>Finds the first step of the shortest walk from a unit to a hex its seat does not hold.</summary>
    /// <remarks>
    /// <para>Purpose: Searches outward from the unit over hexes it can step to, in the order the grid lists neighbors, so the answer never depends on hash order.</para>
    /// <para>When to use: By <see cref="Plan"/>, once for each infantry unit.</para>
    /// <para>Expected outcome: A move to the first hex of the walk, or null when the unit already stands on a hex the seat does not hold or the search finds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The movement ground.</param>
    /// <param name="held">The hexes the seat controls.</param>
    /// <param name="start">The unit's hex.</param>
    /// <param name="unit">The unit.</param>
    private static UnitMove? StepToward(MovementGround ground, HashSet<HexCell> held, HexCell start, UnitId unit)
    {
        if (!held.Contains(start))
        {
            return null;
        }

        Dictionary<HexCell, HexCell> first = [];
        Queue<HexCell> waiting = new([start]);
        HashSet<HexCell> seen = [start];
        while (waiting.TryDequeue(out HexCell current) && seen.Count <= SearchLimit)
        {
            foreach (HexCell next in HexGrid.DiskCells(current, 1).Where(cell => cell != current && LandMovement.CanOccupy(ground, cell) && LandMovement.CanStep(ground, current, cell)))
            {
                if (!seen.Add(next))
                {
                    continue;
                }

                HexCell step = current == start ? next : first[current];
                first[next] = step;
                if (!held.Contains(next))
                {
                    return new UnitMove(unit, step);
                }

                waiting.Enqueue(next);
            }
        }

        return null;
    }
}
