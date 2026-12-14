using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Gathers what a turn left behind for the commanders.</summary>
/// <remarks>
/// <para>Purpose: Ported from the part of the reference's turn finish that builds the lists of removed units, kills, strikes and moves and hands them to the loss notes and to the result of the turn. Everything is derived from the combat ledger, the merged orders and the units before and after.</para>
/// <para>When to use: Once for each resolved turn, after the air bases are checked and the control is settled.</para>
/// <para>Expected outcome: The facts for the result and the facts for the loss notes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TurnAftermath
{
    /// <summary>Gathers the facts of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: The facts of the result and the facts of the loss notes. Seats that are not in the active set have no entry in the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The combat ledger as it stood when the air bases were checked.</param>
    /// <param name="resolving">The state at the start of the resolution.</param>
    /// <param name="merged">The merged orders.</param>
    /// <param name="changes">The control changes.</param>
    /// <param name="active">The led seats that are still in the match.</param>
    /// <param name="marching">The led seats that were in the match while the turn was resolved, including a seat that this turn knocks out.</param>
    public static (TurnFacts Facts, TurnLossFacts Loss) Gather(CombatLedger ledger, MatchState resolving, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, ImmutableArray<ControlChange> changes, IReadOnlyList<SeatId> active, IReadOnlyList<SeatId> marching)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(resolving);
        ArgumentNullException.ThrowIfNull(merged);
        ArgumentNullException.ThrowIfNull(active);
        GameLog.Debug("Gathering the facts of turn {0}", resolving.TurnNumber);
        HashSet<UnitId> lostDrops = [.. ledger.Drops.Where(drop => !drop.ReturnsToBase).Select(drop => drop.Unit)];
        (ImmutableArray<UnitLoss> normal, ImmutableArray<UnitLoss> carriers, ImmutableArray<UnitLoss> cargo) = Split(ledger, lostDrops);
        ImmutableArray<StrikeMove> strikes = [.. ledger.Flights.Where(flight => flight.AttackDie is not null).Select(flight => new StrikeMove(flight.Unit, flight.Owner, flight.Unit.Type, flight.To, flight.Returns))];
        ImmutableArray<StrikeMove> drops = [.. ledger.Drops.Select(drop => new StrikeMove(drop.Unit, drop.Owner, UnitType.Air, drop.Target, drop.ReturnsToBase))];
        TurnLossFacts loss = new()
        {
            Kills = [.. normal.Where(row => row.Cause is LossCause.RangedAttack or LossCause.ReturnFire or LossCause.Melee).Select(row => Edge(ledger, row))],
            DirectKills = [.. normal.Where(row => row.Cause == LossCause.RangedAttack).Select(row => Edge(ledger, row))],
            ReturnKills = [.. normal.Where(row => row.Cause == LossCause.ReturnFire).Select(row => Edge(ledger, row))],
            Removed = [.. normal.Concat(cargo).Select(Snapshot)],
            MissileRemoved = [.. normal.Where(row => row.Cause == LossCause.Missile).Select(Snapshot)],
            AirStrikeRemoved = [.. normal.Where(row => row.Cause is LossCause.AirStrike or LossCause.AntiAir || (row.Cause == LossCause.AirBaseLost && row.By is not null)).Select(Snapshot)],
            DropCarriers = [.. carriers.Select(Snapshot)],
            StrikeMoves = strikes,
            DropMoves = drops,
            Launches = [.. ledger.Launches.Select(launch => new LaunchFact(launch.Unit, launch.Owner, launch.Target, launch.DestroyedAirUnits))],
            StrikeInfrastructure = Events(ledger, false),
            MissileInfrastructure = Events(ledger, true),
            Transitions = [.. changes.Select(change => new ControlTransition(change.Cell, change.To))],
            UnitsBefore = resolving.Units,
            UnitsAfter = ledger.UnitsAfterMovement,
            BaseLoss = [.. normal.Where(row => row.Cause == LossCause.AirBaseLost && row.By is null).Select(row => row.Unit)],
            ControllerBefore = ControllersAt(resolving, strikes.Concat(drops).Select(move => move.Target)),
            CarrierByCargo = CarriersOf(ledger),
            Labels = Labels(ledger, resolving, normal),
        };
        TurnFacts facts = FactsOf(ledger, resolving, merged, loss, normal, active);
        return (facts with { Marched = marching.ToImmutableDictionary(seat => seat, seat => MarchedBy(ledger, resolving, merged, Owner.Of(seat))) }, loss);
    }

    /// <summary>Sorts the losses into the groups the reference keeps.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists removed units by step: missiles, air strikes, ranged fire, melee, then lost air bases, each step followed by the cargo lost with its carriers. Units lost on an air drop are kept apart.</para>
    /// <para>When to use: By Gather.</para>
    /// <para>Expected outcome: The losses of the steps in order, the carriers lost on drops, and the cargo lost on drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger, whose losses are in the order they happened.</param>
    /// <param name="lostDrops">The air units that did not return from a drop.</param>
    private static (ImmutableArray<UnitLoss> Normal, ImmutableArray<UnitLoss> Carriers, ImmutableArray<UnitLoss> Cargo) Split(CombatLedger ledger, HashSet<UnitId> lostDrops)
    {
        List<UnitLoss> normal = [];
        List<UnitLoss> carriers = [];
        List<UnitLoss> cargo = [];
        foreach (UnitLoss loss in ledger.Losses)
        {
            if (lostDrops.Contains(loss.Unit))
            {
                carriers.Add(loss);
            }
            else if (loss.Cause == LossCause.DropLost || (ledger.CarrierOfCargo.TryGetValue(loss.Unit, out UnitId carrier) && lostDrops.Contains(carrier)))
            {
                cargo.Add(loss);
            }
            else
            {
                normal.Add(loss);
            }
        }

        return (Ordered(ledger, normal), [.. carriers], [.. cargo]);
    }

    /// <summary>Orders the losses by step, with cargo after the other losses of its step.</summary>
    /// <remarks>
    /// <para>Purpose: The reference appends the cargo lost with carriers after the units each step removed.</para>
    /// <para>When to use: By Split.</para>
    /// <para>Expected outcome: The losses in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger, for the carriers of lost cargo.</param>
    /// <param name="losses">The losses in the order they happened.</param>
    private static ImmutableArray<UnitLoss> Ordered(CombatLedger ledger, List<UnitLoss> losses)
    {
        Dictionary<UnitId, int> steps = [];
        List<(UnitLoss Loss, int Step, bool IsCargo)> rows = [];
        int last = 0;
        foreach (UnitLoss loss in losses)
        {
            bool isCargo = loss.Cause == LossCause.CarrierLost;
            int step = isCargo ? (ledger.CarrierOfCargo.TryGetValue(loss.Unit, out UnitId carrier) && steps.TryGetValue(carrier, out int found) ? found : last) : StepOf(loss);
            steps[loss.Unit] = step;
            last = step;
            rows.Add((loss, step, isCargo));
        }

        return [.. rows.OrderBy(row => row.Step).ThenBy(row => row.IsCargo).Select(row => row.Loss)];
    }

    /// <summary>Names the step that a loss belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles, air strikes, ranged fire, melee and the rest, then air bases left without an airport.</para>
    /// <para>When to use: By Ordered.</para>
    /// <para>Expected outcome: The step's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loss">The loss.</param>
    private static int StepOf(UnitLoss loss) => loss.Cause switch
    {
        LossCause.Missile => 0,
        LossCause.AirStrike or LossCause.AntiAir => 1,
        LossCause.AirBaseLost => loss.By is null ? 5 : 1,
        LossCause.RangedAttack or LossCause.ReturnFire => 2,
        LossCause.Melee => 3,
        _ => 4,
    };

    /// <summary>Labels the units that took part in a kill.</summary>
    /// <remarks>
    /// <para>Purpose: The reference numbers each side's units of a type by their display order, then numbers any without one after the highest. It does so only for the victims and killers of kill edges, and names every other unit by the number in its ID.</para>
    /// <para>When to use: By <see cref="Gather"/>.</para>
    /// <para>Expected outcome: A label for each victim and killer that is a unit of the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger, for the killers of each loss.</param>
    /// <param name="resolving">The state at the start of the resolution.</param>
    /// <param name="normal">The ordered losses.</param>
    private static Dictionary<UnitId, string> Labels(CombatLedger ledger, MatchState resolving, ImmutableArray<UnitLoss> normal)
    {
        HashSet<UnitId> taking = [];
        foreach (UnitLoss loss in normal.Where(row => row.Cause is LossCause.RangedAttack or LossCause.ReturnFire or LossCause.Melee))
        {
            taking.Add(loss.Unit);
            taking.UnionWith(Killers(ledger, loss));
        }

        Dictionary<UnitId, string> labels = [];
        foreach (IGrouping<(Owner Owner, UnitType Type), MatchUnit> group in resolving.Units.Where(unit => taking.Contains(unit.Id)).GroupBy(unit => (unit.Owner, unit.Id.Type)))
        {
            MatchUnit[] persisted = [.. group.Where(unit => unit.DisplayOrder > 0).OrderBy(unit => unit.DisplayOrder).ThenBy(unit => unit.Id)];
            foreach (MatchUnit unit in persisted)
            {
                labels[unit.Id] = UnitLabels.Of(unit.Id, unit.DisplayOrder);
            }

            int next = persisted.Select(unit => unit.DisplayOrder).DefaultIfEmpty(0).Max();
            foreach (MatchUnit unit in group.Where(unit => unit.DisplayOrder <= 0).OrderBy(unit => unit.Id))
            {
                next++;
                labels[unit.Id] = UnitLabels.Of(unit.Id, next);
            }
        }

        return labels;
    }

    /// <summary>Makes a kill edge from a loss.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's kill edge: a victim and its killers.</para>
    /// <para>When to use: By Gather.</para>
    /// <para>Expected outcome: The edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger, for the killers of the loss.</param>
    /// <param name="loss">The loss.</param>
    private static KillEdge Edge(CombatLedger ledger, UnitLoss loss) => new(loss.Unit, Killers(ledger, loss));

    /// <summary>Finds the units of the hitting side that took a loss.</summary>
    /// <remarks>
    /// <para>Purpose: The ledger keeps them apart from the stored loss row.</para>
    /// <para>When to use: By Edge and Labels.</para>
    /// <para>Expected outcome: The killers, or an empty array for a loss without a fight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="loss">The loss.</param>
    private static ImmutableArray<UnitId> Killers(CombatLedger ledger, UnitLoss loss) => ledger.KillersOf.TryGetValue(loss.Unit, out ImmutableArray<UnitId> killers) ? killers : [];

    /// <summary>Makes a snapshot of a removed unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's removed unit snapshot.</para>
    /// <para>When to use: By Gather.</para>
    /// <para>Expected outcome: The snapshot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loss">The loss.</param>
    private static RemovedUnit Snapshot(UnitLoss loss) => new(loss.Unit, loss.Owner, loss.Unit.Type, loss.Cell);

    /// <summary>Lists the infrastructure destroyed by missiles or by air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps the two lists apart and puts the missiles first.</para>
    /// <para>When to use: By Gather and by the facts of the result.</para>
    /// <para>Expected outcome: The events in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="fromMissile">True for missiles, false for air strikes.</param>
    private static ImmutableArray<InfrastructureEvent> Events(CombatLedger ledger, bool fromMissile) =>
        [.. ledger.InfrastructureLosses.Where(row => ledger.MissileDamage.Contains(row) == fromMissile).Select(row => new InfrastructureEvent(row.Cell, row.Type, row.Cells, row.AirUnits))];

    /// <summary>Reads the controller of each hex before control was settled.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads it for the hexes that air units attacked.</para>
    /// <para>When to use: By Gather.</para>
    /// <para>Expected outcome: A map from the hexes that someone controlled to their controllers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state at the start of the resolution.</param>
    /// <param name="hexes">The hexes.</param>
    private static Dictionary<HexCell, Owner> ControllersAt(MatchState state, IEnumerable<HexCell> hexes)
    {
        Dictionary<HexCell, Owner> result = [];
        foreach (HexCell hex in hexes.Distinct())
        {
            if (state.Control.TryGetValue(hex, out Owner controller))
            {
                result[hex] = controller;
            }
        }

        return result;
    }

    /// <summary>Finds the carrier of each unit that was lost with a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The reference merges the carriers of ships and of air drops.</para>
    /// <para>When to use: By Gather.</para>
    /// <para>Expected outcome: A map from cargo to carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    private static Dictionary<UnitId, UnitId> CarriersOf(CombatLedger ledger)
    {
        Dictionary<UnitId, UnitId> result = [];
        foreach ((UnitId cargo, UnitId carrier) in ledger.CarrierOfCargo)
        {
            result[cargo] = carrier;
        }

        foreach (AirDropRecord drop in ledger.Drops)
        {
            foreach (UnitId infantry in drop.Infantry)
            {
                result.TryAdd(infantry, drop.Unit);
            }
        }

        return result;
    }

    /// <summary>Builds the facts of the result.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's combatants, removed units, destroyed infrastructure and marches of each led seat.</para>
    /// <para>When to use: By Gather.</para>
    /// <para>Expected outcome: The facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="resolving">The state at the start of the resolution.</param>
    /// <param name="merged">The merged orders.</param>
    /// <param name="loss">The facts of the loss notes.</param>
    /// <param name="normal">The ordered losses.</param>
    /// <param name="active">The led seats that are still in the match.</param>
    private static TurnFacts FactsOf(CombatLedger ledger, MatchState resolving, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, TurnLossFacts loss, ImmutableArray<UnitLoss> normal, IReadOnlyList<SeatId> active)
    {
        ImmutableArray<RangedAttack> ranged = [.. merged.SelectMany(row => row.Orders.Normalized().RangedAttacks)];
        HashSet<HexCell> defenderHexes = [.. ranged.Select(attack => attack.Target)];
        HashSet<UnitId> present = [.. ledger.State.Units.Select(unit => unit.Id)];
        HashSet<UnitId> removed = [.. normal.Select(row => row.Unit)];
        ImmutableDictionary<SeatId, ImmutableArray<UnitId>>.Builder combatants = ImmutableDictionary.CreateBuilder<SeatId, ImmutableArray<UnitId>>();
        ImmutableDictionary<SeatId, ImmutableArray<UnitId>>.Builder removedBySeat = ImmutableDictionary.CreateBuilder<SeatId, ImmutableArray<UnitId>>();
        ImmutableDictionary<SeatId, bool>.Builder marched = ImmutableDictionary.CreateBuilder<SeatId, bool>();
        ImmutableDictionary<SeatId, bool>.Builder observed = ImmutableDictionary.CreateBuilder<SeatId, bool>();
        foreach (SeatId seat in active)
        {
            Owner owner = Owner.Of(seat);
            IEnumerable<UnitId> attackers = ranged.Where(attack => resolving.Units.Any(unit => unit.Id == attack.Unit && unit.Owner == owner)).Select(attack => attack.Unit);
            IEnumerable<UnitId> defenders = resolving.Units.Where(unit => unit.Owner == owner && defenderHexes.Contains(unit.Cell)).Select(unit => unit.Id);
            IEnumerable<UnitId> fighters = ledger.UnitsAfterMovement.Where(unit => unit.Owner == owner && unit.Carrier is null && ledger.FoughtHexes.Contains(unit.Cell)).Select(unit => unit.Id);
            combatants[seat] = [.. attackers.Concat(defenders).Concat(fighters).Distinct().Where(id => present.Contains(id) || removed.Contains(id))];
            removedBySeat[seat] = [.. normal.Where(row => row.Owner == owner).Select(row => row.Unit)];
            marched[seat] = MarchedBy(ledger, resolving, merged, owner);
            observed[seat] = OthersActed(ledger, resolving, merged, seat);
        }

        return new TurnFacts(combatants.ToImmutable(), [.. normal.Select(row => row.Unit)], removedBySeat.ToImmutable(), [.. loss.MissileInfrastructure.Concat(loss.StrikeInfrastructure)], marched.ToImmutable(), observed.ToImmutable());
    }

    /// <summary>Tells whether a seat marched.</summary>
    /// <remarks>
    /// <para>Purpose: True when the seat crossed a hex or ordered a unit away from where it stood.</para>
    /// <para>When to use: By FactsOf.</para>
    /// <para>Expected outcome: The flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="resolving">The state at the start of the resolution.</param>
    /// <param name="merged">The merged orders.</param>
    /// <param name="owner">The seat's owner.</param>
    private static bool MarchedBy(CombatLedger ledger, MatchState resolving, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, Owner owner) =>
        (ledger.Traversed.TryGetValue(owner, out ImmutableSortedSet<HexCell>? crossed) && crossed.Count > 0)
        || merged.SelectMany(row => row.Orders.Normalized().Moves).Any(move => resolving.Units.FirstOrDefault(unit => unit.Id == move.Unit) is { } unit && unit.Owner == owner && unit.Cell != move.To);

    /// <summary>Tells whether another seat did something a seat can notice.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>enemyHadStrategicResolutionObservableActions</c> for every other seat, not for the one human of the reference. A seat counts when it marched, ferried, struck from the air, dropped troops, launched a missile at a hex the seat held, or owned a unit that killed another.</para>
    /// <para>When to use: By FactsOf, once for each led seat.</para>
    /// <para>Expected outcome: The flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="resolving">The state at the start of the resolution.</param>
    /// <param name="merged">The merged orders.</param>
    /// <param name="seat">The led seat.</param>
    private static bool OthersActed(CombatLedger ledger, MatchState resolving, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, SeatId seat)
    {
        Owner own = Owner.Of(seat);
        foreach (MatchSeat other in resolving.Seats.Where(candidate => candidate.Id != seat))
        {
            Owner owner = Owner.Of(other.Id);
            if (MarchedBy(ledger, resolving, merged, owner))
            {
                return true;
            }

            foreach (OrderSet orders in merged.Where(row => row.Owner == owner).Select(row => row.Orders.Normalized()))
            {
                if (!orders.Ferries.IsEmpty || !orders.AirStrikes.IsEmpty || !orders.AirDrops.IsEmpty || orders.MissileLaunches.Any(launch => resolving.Control.TryGetValue(launch.Target, out Owner holder) && holder == own))
                {
                    return true;
                }
            }
        }

        return ledger.KillersOf.Values.Any(killers => killers.Any(killer => resolving.Units.FirstOrDefault(unit => unit.Id == killer)?.Owner is { } owner && owner != own && owner.Seat is not null));
    }
}
