using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Moves the units of a turn after the ranged fire, and carries out the ferries.</summary>
/// <remarks>
/// <para>Purpose: Ports the movement of the reference's ready pipeline: head-on contact, the hexes that the moves cross, all moves at once, the cargo that follows its ship, then the ferries in list order and the cargo that follows its air unit.</para>
/// <para>When to use: By <see cref="TurnCombat"/>, after the ranged fire and before melee.</para>
/// <para>Expected outcome: The units on their new hexes, the traversed hexes and the head-on and ferry rows in the ledger.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TurnMovement
{
    /// <summary>Makes the moves and the ferries of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Orders of units that are gone are ignored, and so are orders of air units and missiles. A passenger that is told to enter another hex goes ashore first. Only a unit of an owner whose moves unload is in that case (<see cref="AshoreRules.MoveUnloads"/>). A move of any other unit aboard is ignored.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The ledger's state holds the new positions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="sentMoves">The moves of every owner, in resolution order.</param>
    /// <param name="ferries">The ferry orders of every owner, in resolution order.</param>
    /// <param name="random">The random sources.</param>
    public static void Resolve(CombatLedger ledger, IReadOnlyList<UnitMove> sentMoves, IReadOnlyList<FerryOrder> ferries, IRandomSources random)
    {
        GameLog.Debug("Moving {0} units and flying {1} ferries", sentMoves.Count, ferries.Count);
        // A march of a unit that boarded this turn was merged before it boarded, so a unit aboard whose owner's moves do not unload stays on its carrier.
        HashSet<UnitId> staying = [.. ledger.State.Units.Where(unit => unit.Carrier is not null && !AshoreRules.MoveUnloads(ledger.State, unit.Owner)).Select(unit => unit.Id)];
        List<UnitMove> moves = [.. sentMoves.Where(move => !staying.Contains(move.Unit))];
        ImmutableArray<MatchUnit> atStart = ledger.State.Units;
        (ImmutableArray<HeadOnRecord> contacts, HashSet<UnitId> cancelled) = HeadOnContact.Resolve(ledger.State, Movers(ledger.State, moves), random);
        ledger.HeadOnContacts = contacts;
        List<UnitMove> kept = [.. moves.Where(move => !cancelled.Contains(move.Unit))];
        ledger.Traversed = Traversal.Collect(ledger.Map.Hexes.Keys.ToFrozenSet(), ledger.State.Units, kept);
        ledger.State = Cargo.Follow(PreviousHexMemory.Record(ledger.State, ledger.State with { Units = Moved(ledger.State.Units, kept) }));
        foreach (FerryOrder ferry in ferries)
        {
            Fly(ledger, ferry);
        }

        ledger.State = Cargo.Follow(ledger.State);
        RecordMoves(ledger, atStart);
    }

    /// <summary>Writes down each unit that changed hex during the stage, for the playback.</summary>
    /// <remarks>
    /// <para>Purpose: Comparing the hex at the start with the hex at the end catches marches, ferries, units that went ashore and cargo that moved with its carrier. Only a ferry and its cargo have a path. A unit that is still aboard at the end moved with its carrier, and one that is not moved by itself, because a move takes a unit off its carrier. This only reads results.</para>
    /// <para>When to use: At the end of <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: One row for each unit whose hex changed, in the order of the units at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="atStart">The units before the stage.</param>
    private static void RecordMoves(CombatLedger ledger, ImmutableArray<MatchUnit> atStart)
    {
        Dictionary<UnitId, MatchUnit> atEnd = ledger.State.Units.ToDictionary(unit => unit.Id);
        foreach (MatchUnit before in atStart)
        {
            if (atEnd.TryGetValue(before.Id, out MatchUnit? after) && after.Cell != before.Cell)
            {
                ImmutableArray<HexCell> path = ledger.Ferries.FirstOrDefault(ferry => ferry.Unit == (after.Carrier ?? before.Id))?.Path ?? [];
                ledger.UnitMoves.Add(new UnitMoveRecord(before.Id, before.Owner, before.Cell, after.Cell, path) { Carrier = after.Carrier });
            }
        }
    }

    /// <summary>Lists the units whose order leads to another hex.</summary>
    /// <remarks>
    /// <para>Purpose: One entry for each unit in the order of its first order, with the destination of its last. A passenger is no mover.</para>
    /// <para>When to use: Before the head-on check.</para>
    /// <para>Expected outcome: The movers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="moves">The moves.</param>
    private static List<HeadOnMover> Movers(MatchState state, IReadOnlyList<UnitMove> moves)
    {
        Dictionary<UnitId, HexCell> destination = [];
        List<UnitId> order = [];
        foreach (UnitMove move in moves)
        {
            if (destination.TryAdd(move.Unit, move.To))
            {
                order.Add(move.Unit);
            }
            else
            {
                destination[move.Unit] = move.To;
            }
        }

        Dictionary<UnitId, MatchUnit> byId = state.Units.ToDictionary(unit => unit.Id);
        return [.. order.Where(id => byId.TryGetValue(id, out MatchUnit? unit) && unit.Cell != destination[id] && unit.Carrier is null)
            .Select(id => new HeadOnMover(id, byId[id].Owner, byId[id].Cell, destination[id]))];
    }

    /// <summary>Applies the moves to the units, all in the order of the orders.</summary>
    /// <remarks>
    /// <para>Purpose: A later order for the same unit wins. Air units and missiles never move this way.</para>
    /// <para>When to use: After the traversal was collected.</para>
    /// <para>Expected outcome: The units with their new hexes, in the order of the table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units before the moves.</param>
    /// <param name="moves">The moves that were not cancelled.</param>
    private static ImmutableArray<MatchUnit> Moved(ImmutableArray<MatchUnit> units, List<UnitMove> moves)
    {
        MatchUnit[] result = [.. units];
        Dictionary<UnitId, int> index = [];
        for (int position = 0; position < result.Length; position++)
        {
            index[result[position].Id] = position;
        }

        foreach (UnitMove move in moves)
        {
            if (!index.TryGetValue(move.Unit, out int position) || result[position].Type is UnitType.Air or UnitType.Missile)
            {
                continue;
            }

            MatchUnit unit = result[position];
            if (unit.Carrier is { } carrier)
            {
                if (index.TryGetValue(carrier, out int ship) && result[ship].Cell == move.To)
                {
                    continue;
                }

                unit = unit with { Carrier = null };
            }

            result[position] = unit with { Cell = move.To };
        }

        return [.. result];
    }

    /// <summary>Carries out one ferry.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the route again in the true state and checks nothing else. A unit that cannot fly stays if its base is still an airport its owner controls, and is lost with its cargo if not.</para>
    /// <para>When to use: For each ferry order, in list order.</para>
    /// <para>Expected outcome: The unit on its destination and a row in the ledger, or the unit lost, or no change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="ferry">The order.</param>
    private static void Fly(CombatLedger ledger, FerryOrder ferry)
    {
        MatchUnit? unit = ledger.State.Units.FirstOrDefault(candidate => candidate.Id == ferry.Unit);
        if (unit is null || unit.Type != UnitType.Air || unit.Cell == ferry.Destination)
        {
            return;
        }

        FerryRoute route = FerryRoutes.Find(ledger.Map, ledger.State, unit, ferry.Destination);
        if (route.Reachable)
        {
            ledger.State = PreviousHexMemory.Record(ledger.State, ledger.State with { Units = [.. ledger.State.Units.Select(candidate => candidate.Id == unit.Id ? candidate with { Cell = ferry.Destination } : candidate)] });
            ledger.Ferries.Add(new FerryMove(unit.Id, unit.Owner, unit.Cell, ferry.Destination, route.Path));
            return;
        }

        bool stillABase = ledger.State.Infrastructure.GetValueOrDefault(unit.Cell).Airports > 0
            && ledger.State.Control.TryGetValue(unit.Cell, out Owner controller) && controller == unit.Owner;
        if (!stillABase)
        {
            CombatLosses.Remove(ledger, [unit], unit.Cell, LossCause.FerryFailed, null);
        }
    }
}
