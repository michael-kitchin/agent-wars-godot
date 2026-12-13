using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Resolves one turn of a match.</summary>
/// <remarks>
/// <para>Purpose: The one place that turns the orders of all seats into the next state: standing orders, explicit moves, control, production, payroll, hires, the outcome and what each seat now knows.</para>
/// <para>When to use: Once per turn, when the host has the moves of every seat.</para>
/// <para>Expected outcome: The same result for the same state, moves and random sources, whatever the order in which the seats' moves arrived.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrategicTurn
{
    /// <summary>Resolves the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's order. Each seat's standing orders see the same positions because nothing has moved yet, an explicit move replaces the generated one for its unit, all units move at once, and then control, production, payroll, hires, the outcome and the intel follow. Combat belongs between the moves and control and is not ported yet.</para>
    /// <para>When to use: Once per turn.</para>
    /// <para>Expected outcome: The new state and one report for each seat.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is not planning, as <see cref="TurnLifecycle.BeginResolution"/> says.</para>
    /// </remarks>
    /// <param name="state">The match, in planning.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="moves">The explicit moves of each seat. A seat that sent none has no entry.</param>
    /// <param name="random">The random sources.</param>
    public static TurnResult Resolve(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, ImmutableArray<UnitMove>> moves, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Resolving turn {0}", state.TurnNumber);
        MatchState resolving = TurnLifecycle.BeginResolution(state);
        (MatchState followed, Dictionary<UnitId, UnitMove> chosen) = ChooseMoves(map, resolving, moves);
        IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> traversed = Traversal.Collect(map.Hexes.Keys.ToFrozenSet(), followed.Units, chosen.Values);
        MatchState moved = followed with { Units = [.. followed.Units.Select(unit => chosen.TryGetValue(unit.Id, out UnitMove move) ? unit with { Cell = move.To } : unit)] };

        // Combat will resolve here, after the moves and before control, once it is ported.
        (MatchState controlled, ImmutableArray<ControlChange> changes) = ControlResolution.Resolve(moved, traversed);
        (MatchState produced, ImmutableArray<ProductionReport> built) = ProductionPass.Run(map, controlled, random);
        (MatchState paid, ImmutableArray<Desertion> deserted) = Payroll.Run(map, produced, random);
        HireOutcome hires = HireFilling.Fill(map, paid, random);
        MatchState finished = TurnLifecycle.FinishTurn(hires.State, map);
        MatchState known = IntelRefresh.Apply(map, finished, traversed);
        ImmutableArray<TurnReport> reports = Reports(map, known, resolving, built, deserted, hires, changes);
        MatchState reported = known with { Seats = [.. known.Seats.Select(seat => seat with { LastTurn = reports.FirstOrDefault(report => report.Seat == seat.Id) })] };
        return new TurnResult(reported, reports);
    }

    /// <summary>Follows the standing orders and merges the explicit moves.</summary>
    /// <remarks>
    /// <para>Purpose: Goes through the seats that are still in, in seat order, and then Neutral. Each follows its orders from the same positions, and an explicit move of the seat replaces the generated move of its unit. A move of a unit that the seat does not own, or of an air unit or a missile, is dropped, and so is a move that stays on the unit's hex.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The state with the orders' progress, and the move for each unit that changes hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match, resolving.</param>
    /// <param name="moves">The explicit moves of each seat.</param>
    private static (MatchState State, Dictionary<UnitId, UnitMove> Moves) ChooseMoves(GameMap map, MatchState state, IReadOnlyDictionary<SeatId, ImmutableArray<UnitMove>> moves)
    {
        MatchState current = state;
        Dictionary<UnitId, UnitMove> chosen = [];
        IEnumerable<Owner> owners = state.Seats.Where(seat => seat.IsActive).Select(seat => Owner.Of(seat.Id)).Append(Owner.Neutral);
        foreach (Owner owner in owners)
        {
            GeneratedOrders generated = StandingOrderActions.Generate(map, current, owner);
            current = generated.State;
            foreach (UnitMove move in generated.Orders.Moves)
            {
                chosen[move.Unit] = move;
            }

            if (owner.Seat is { } seat && moves.TryGetValue(seat, out ImmutableArray<UnitMove> explicitMoves) && !explicitMoves.IsDefault)
            {
                foreach (UnitMove move in explicitMoves.Where(move => current.Units.Any(unit => unit.Id == move.Unit && unit.Owner == owner)))
                {
                    chosen[move.Unit] = move;
                }
            }
        }

        Dictionary<UnitId, MatchUnit> byId = current.Units.ToDictionary(unit => unit.Id);
        foreach (UnitMove move in chosen.Values.ToArray())
        {
            if (byId[move.Unit].Cell == move.To || byId[move.Unit].Type is UnitType.Air or UnitType.Missile)
            {
                chosen.Remove(move.Unit);
            }
        }

        return (current, chosen);
    }

    /// <summary>Builds the report of each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat its own results, and names who took a lost hex only when the seat knows the controller after the turn.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: One report for each seat, in the order of the seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="after">The state after the turn.</param>
    /// <param name="before">The state when the turn began.</param>
    /// <param name="built">The production reports.</param>
    /// <param name="deserted">The desertions.</param>
    /// <param name="hires">The hires.</param>
    /// <param name="changes">The control changes.</param>
    private static ImmutableArray<TurnReport> Reports(GameMap map, MatchState after, MatchState before, ImmutableArray<ProductionReport> built, ImmutableArray<Desertion> deserted, HireOutcome hires, ImmutableArray<ControlChange> changes)
    {
        ImmutableArray<TurnReport>.Builder reports = ImmutableArray.CreateBuilder<TurnReport>();
        foreach (MatchSeat seat in before.Seats)
        {
            Owner owner = Owner.Of(seat.Id);
            SeatPerspective perspective = SeatPerspective.For(map, after, seat.Id);
            SeatHires? hired = hires.Seats.FirstOrDefault(row => row.Seat == seat.Id);
            reports.Add(new TurnReport(
                seat.Id,
                built.FirstOrDefault(row => row.Seat == seat.Id) ?? new ProductionReport(seat.Id, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []),
                hired?.Hired ?? 0,
                hired?.Unfilled ?? 0,
                hired?.Refunded ?? 0,
                deserted.FirstOrDefault(row => row.Seat == seat.Id)?.Units ?? [],
                [.. changes.Where(change => change.To == owner).Select(change => change.Cell).Order()],
                [.. changes.Where(change => change.From == owner && change.To != owner).OrderBy(change => change.Cell).Select(change => new LostHex(change.Cell, perspective.KnowsController(change.Cell) ? change.To : null))]));
        }

        return reports.ToImmutable();
    }
}
