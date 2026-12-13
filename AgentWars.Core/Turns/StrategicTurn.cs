using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Combat;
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
    /// <para>Purpose: Merges each seat's orders with the orders its standing orders give, then resolves the turn in the reference's order: missiles, strikes, drops, ranged fire, head-on contact, moves and ferries, melee and sieges, control, the loss of air units without a base, production, payroll, hires, the outcome and the intel.</para>
    /// <para>When to use: Once per turn, when the host has the orders of every seat.</para>
    /// <para>Expected outcome: The new state and one report for each seat. The same result for the same state, orders and random sources, whatever the order in which the seats' orders or their rows arrived.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is not planning, as <see cref="TurnLifecycle.BeginResolution"/> says.</para>
    /// </remarks>
    /// <param name="state">The match, in planning.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="orders">The explicit orders of each seat. A seat that sent none has no entry.</param>
    /// <param name="random">The random sources.</param>
    public static TurnResult Resolve(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, OrderSet> orders, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Resolving turn {0}", state.TurnNumber);
        if (state.Phase != MatchPhase.Planning)
        {
            _ = TurnLifecycle.BeginResolution(state);
        }

        MatchState prepared = NeutralTransports.Prepare(map, state);
        (MatchState followed, List<(Owner Owner, OrderSet Orders)> merged) = OrderMerge.Merge(map, prepared, orders);
        return ResolveMerged(followed, map, merged, new HashSet<HexCell>(), random);
    }

    /// <summary>Resolves a turn whose orders are already merged.</summary>
    /// <remarks>
    /// <para>Purpose: The steps of the turn after the merge, with the hexes whose melee and siege are left to a tactical battle given as an argument. Tests that replay recorded turns call it with the recorded orders in their recorded order.</para>
    /// <para>When to use: By <see cref="Resolve"/> and by the replay tests.</para>
    /// <para>Expected outcome: The new state and one report for each seat.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is not planning, as <see cref="TurnLifecycle.BeginResolution"/> says.</para>
    /// </remarks>
    /// <param name="state">The match, in planning, after the standing orders were followed.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="merged">The orders of each owner, in resolution order.</param>
    /// <param name="hexesLeftToBattle">The hexes whose melee and siege are left to a tactical battle.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="hiresInOrder">The hire orders in the order they were placed across seats, which a recording gives, or null to sort them by seat and number.</param>
    internal static TurnResult ResolveMerged(MatchState state, GameMap map, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, IReadOnlySet<HexCell> hexesLeftToBattle, IRandomSources random, IReadOnlyList<SeatHireOrder>? hiresInOrder = null)
    {
        MatchState resolving = TurnLifecycle.BeginResolution(state);
        CombatLedger ledger = TurnCombat.Resolve(map, resolving, merged, random, hexesLeftToBattle);
        ImmutableArray<FortificationReport> fortifications = FortificationCombat.Reports(ledger);
        (MatchState controlled, ImmutableArray<ControlChange> changes) = ControlResolution.Resolve(ledger.State, ledger.Traversed);
        ledger.State = controlled;
        InvalidAirBase.Remove(ledger);
        (MatchState produced, ImmutableArray<ProductionReport> built) = ProductionPass.Run(map, ledger.State, random);
        (MatchState paid, ImmutableArray<Desertion> deserted) = Payroll.Run(map, produced, random);
        HireOutcome hires = HireFilling.Fill(map, paid, random, hiresInOrder);
        MatchState finished = TurnLifecycle.FinishTurn(hires.State, map);
        MatchState known = IntelRefresh.Apply(map, finished, ledger.Traversed);
        ImmutableArray<(SeatId Seat, CombatReport Report)> combat = [.. known.Seats.Select(seat => (seat.Id, CombatReports.For(map, ledger, fortifications, resolving, known, seat.Id)))];
        ImmutableArray<TurnReport> reports = Reports(map, known, new TurnParts(built, deserted, hires, changes, combat));
        MatchState reported = known with { Seats = [.. known.Seats.Select(seat => seat with { LastTurn = reports.FirstOrDefault(report => report.Seat == seat.Id) })] };
        return new TurnResult(reported, reports)
        {
            Playbacks = [.. combat.Select(row => new SeatPlayback(row.Seat, TurnPlaybacks.For(map, ledger, resolving, known, row.Seat, row.Report)))],
            FullPlayback = TurnPlaybacks.Full(ledger, resolving),
        };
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
    /// <param name="parts">The production reports, desertions, hires, control changes and combat reports of the turn.</param>
    private static ImmutableArray<TurnReport> Reports(GameMap map, MatchState after, TurnParts parts)
    {
        ImmutableArray<TurnReport>.Builder reports = ImmutableArray.CreateBuilder<TurnReport>();
        foreach (MatchSeat seat in after.Seats)
        {
            Owner owner = Owner.Of(seat.Id);
            SeatPerspective perspective = SeatPerspective.For(map, after, seat.Id);
            SeatHires? hired = parts.Hires.Seats.FirstOrDefault(row => row.Seat == seat.Id);
            reports.Add(new TurnReport(
                seat.Id,
                parts.Built.FirstOrDefault(row => row.Seat == seat.Id) ?? new ProductionReport(seat.Id, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []),
                hired?.Hired ?? 0,
                hired?.Unfilled ?? 0,
                hired?.Refunded ?? 0,
                parts.Deserted.FirstOrDefault(row => row.Seat == seat.Id)?.Units ?? [],
                [.. parts.Changes.Where(change => change.To == owner).Select(change => change.Cell).Order()],
                [.. parts.Changes.Where(change => change.From == owner && change.To != owner).OrderBy(change => change.Cell).Select(change => new LostHex(change.Cell, perspective.KnowsController(change.Cell) ? change.To : null))])
            {
                Combat = parts.Combat.First(row => row.Seat == seat.Id).Report,
            });
        }

        return reports.ToImmutable();
    }
}

/// <summary>What the turn's steps produced, for the seats' reports.</summary>
/// <remarks>
/// <para>Purpose: Keeps the report builder's argument list short.</para>
/// <para>When to use: By <see cref="StrategicTurn"/> only.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Built">The production reports.</param>
/// <param name="Deserted">The desertions.</param>
/// <param name="Hires">The hires.</param>
/// <param name="Changes">The control changes.</param>
/// <param name="Combat">The combat report of each seat.</param>
internal sealed record TurnParts(ImmutableArray<ProductionReport> Built, ImmutableArray<Desertion> Deserted, HireOutcome Hires, ImmutableArray<ControlChange> Changes, ImmutableArray<(SeatId Seat, CombatReport Report)> Combat);
