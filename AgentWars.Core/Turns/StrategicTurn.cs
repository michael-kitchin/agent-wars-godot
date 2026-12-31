using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Movement;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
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
    public static TurnResult Resolve(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, OrderSet> orders, IRandomSources random) =>
        Resolve(state, map, orders, random, ImmutableHashSet<SeatId>.Empty);

    /// <summary>Resolves the turn and writes the memory of the seats that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: The same resolution as the overload without led seats, except that the entry of a led seat is its complete set and its standing orders are not followed again, and in addition each led seat that is still in the match gets the loss events, the loss notes of the turn and the new contacts in its memory, and the result carries the turn's facts.</para>
    /// <para>When to use: By the host, for a match that has a seat whose commander is a model.</para>
    /// <para>Expected outcome: The same state as the other overload apart from the memories of the led seats.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is not planning, as <see cref="TurnLifecycle.BeginResolution"/> says.</para>
    /// </remarks>
    /// <param name="state">The match, in planning.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="orders">The explicit orders of each seat. A seat that sent none has no entry. The entry of a led seat is its complete set from <see cref="Consultations.TurnOrders.Gather"/>, and the state is the one that came back with it.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="ledSeats">The seats that a model leads.</param>
    public static TurnResult Resolve(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, OrderSet> orders, IRandomSources random, IReadOnlySet<SeatId> ledSeats)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Resolving turn {0}", state.TurnNumber);
        (MatchState followed, List<(Owner Owner, OrderSet Orders)> merged) = MergeOrders(state, map, orders, ledSeats);
        return ResolveMerged(followed, map, merged, new HashSet<HexCell>(), random, new TurnExtras(null, ledSeats));
    }

    /// <summary>Resolves the turn up to the moment before melee and stops there.</summary>
    /// <remarks>
    /// <para>Purpose: The first half of a turn that may pause for a tactical battle, as the reference's ready step does: standing orders, boardings, missiles, strikes, drops, ranged fire and the moves, with the melee candidates listed and nothing after them done.</para>
    /// <para>When to use: By the host, when battles are on, in place of <see cref="Resolve(MatchState, GameMap, IReadOnlyDictionary{SeatId, OrderSet}, IRandomSources, IReadOnlySet{SeatId})"/>.</para>
    /// <para>Expected outcome: A paused turn that <see cref="Finish"/> ends. With no hex left to a battle the result equals that of the unpaused turn, except that melee and what follows draw from the stream opened again.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is not planning, as <see cref="TurnLifecycle.BeginResolution"/> says.</para>
    /// </remarks>
    /// <param name="state">The match, in planning.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="orders">The explicit orders of each seat.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="ledSeats">The seats that a model leads.</param>
    public static PausedTurn ResolveToMelee(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, OrderSet> orders, IRandomSources random, IReadOnlySet<SeatId> ledSeats)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(ledSeats);
        GameLog.Debug("Resolving turn {0} up to melee", state.TurnNumber);
        (MatchState followed, List<(Owner Owner, OrderSet Orders)> merged) = MergeOrders(state, map, orders, ledSeats);
        return ResolveMergedToMelee(followed, map, merged, random, new TurnExtras(null, ledSeats));
    }

    /// <summary>Pauses a turn whose orders are already merged, before melee.</summary>
    /// <remarks>
    /// <para>Purpose: The first half of <see cref="ResolveMerged(MatchState, GameMap, IReadOnlyList{ValueTuple{Owner, OrderSet}}, IReadOnlySet{HexCell}, IRandomSources, TurnExtras)"/> for the replay tests, which give the recorded orders in their recorded order and the recorded hires.</para>
    /// <para>When to use: By <see cref="ResolveToMelee"/> and by the tests that play recorded turns through <see cref="Finish"/>.</para>
    /// <para>Expected outcome: A paused turn that <see cref="Finish"/> ends.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is not planning, as <see cref="TurnLifecycle.BeginResolution"/> says.</para>
    /// </remarks>
    /// <param name="state">The match, in planning, after the standing orders were followed.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="merged">The merged orders in resolution order.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="extras">The hires in order and the led seats.</param>
    internal static PausedTurn ResolveMergedToMelee(MatchState state, GameMap map, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, IRandomSources random, TurnExtras extras)
    {
        MatchState resolving = TurnLifecycle.BeginResolution(state);
        CombatLedger ledger = TurnCombat.ResolveToMelee(map, resolving, merged, random);
        return new PausedTurn(resolving, ledger, merged, extras);
    }

    /// <summary>Ends a paused turn.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the combat stream again with the same seed and as many draws skipped as were made, as the reference's resolve step does, then runs melee, sieges and everything after them. The hexes left to a battle are not fought over in melee.</para>
    /// <para>When to use: Once for each paused turn, after the offers were answered.</para>
    /// <para>Expected outcome: The turn's result. The set of humans who fought and the battle count are cleared for the next turn.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the turn was already finished.</para>
    /// </remarks>
    /// <param name="paused">The paused turn.</param>
    /// <param name="battleHexes">The hexes whose melee and siege are left to a battle.</param>
    /// <param name="random">The random sources.</param>
    public static TurnResult Finish(PausedTurn paused, IReadOnlySet<HexCell> battleHexes, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(paused);
        ArgumentNullException.ThrowIfNull(battleHexes);
        ArgumentNullException.ThrowIfNull(random);
        if (paused.Finished)
        {
            throw new InvalidOperationException("The paused turn was already finished.");
        }

        paused.Finished = true;
        GameLog.Debug("Finishing the paused turn {0} after {1} draws", paused.TurnNumber, paused.DrawsBeforeMelee);
        TurnCombat.ResumeMelee(paused.Ledger, paused.CombatSeed, paused.DrawsBeforeMelee, battleHexes, random);
        return Complete(paused.Resolving, paused.Ledger.Map, paused.Merged, paused.Ledger, paused.Extras, random);
    }

    /// <summary>Ends a turn that ran up to melee and offered no battle, on its first combat stream.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens the combat stream again only for a turn that paused. A turn with no offer goes on drawing from the stream it opened, so its draw log holds one combat stream, as with battles off.</para>
    /// <para>When to use: Once, when <see cref="ResolveToMelee"/> gave a turn that has nothing to offer.</para>
    /// <para>Expected outcome: The same result and draw log as <see cref="Resolve(MatchState, GameMap, IReadOnlyDictionary{SeatId, OrderSet}, IRandomSources, IReadOnlySet{SeatId})"/>.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the turn was already finished.</para>
    /// </remarks>
    /// <param name="paused">The turn, run up to its melee.</param>
    /// <param name="random">The random sources.</param>
    public static TurnResult Continue(PausedTurn paused, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(paused);
        ArgumentNullException.ThrowIfNull(random);
        if (paused.Finished)
        {
            throw new InvalidOperationException("The paused turn was already finished.");
        }

        paused.Finished = true;
        GameLog.Debug("Continuing turn {0} without a pause", paused.TurnNumber);
        TurnCombat.ResolveMelee(paused.Ledger, new HashSet<HexCell>());
        return Complete(paused.Resolving, paused.Ledger.Map, paused.Merged, paused.Ledger, paused.Extras, random);
    }

    /// <summary>Follows the standing orders and merges them with the explicit orders.</summary>
    /// <remarks>
    /// <para>Purpose: The first steps of a turn, shared by the turn that never pauses and the one that may.</para>
    /// <para>When to use: By <see cref="Resolve(MatchState, GameMap, IReadOnlyDictionary{SeatId, OrderSet}, IRandomSources, IReadOnlySet{SeatId})"/> and <see cref="ResolveToMelee"/>.</para>
    /// <para>Expected outcome: The state after the standing orders were followed, and the merged orders in resolution order.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is not planning and cannot begin resolution.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="orders">The explicit orders of each seat.</param>
    /// <param name="ledSeats">The seats that a model leads.</param>
    private static (MatchState Followed, List<(Owner Owner, OrderSet Orders)> Merged) MergeOrders(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, OrderSet> orders, IReadOnlySet<SeatId> ledSeats)
    {
        if (state.Phase != MatchPhase.Planning)
        {
            _ = TurnLifecycle.BeginResolution(state);
        }

        MatchState prepared = NeutralTransports.Prepare(map, state);
        return OrderMerge.Merge(map, prepared, orders, ledSeats);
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
    internal static TurnResult ResolveMerged(MatchState state, GameMap map, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, IReadOnlySet<HexCell> hexesLeftToBattle, IRandomSources random, IReadOnlyList<SeatHireOrder>? hiresInOrder = null) =>
        ResolveMerged(state, map, merged, hexesLeftToBattle, random, new TurnExtras(hiresInOrder, ImmutableHashSet<SeatId>.Empty));

    /// <summary>Resolves a turn whose orders are already merged, with the extras of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The steps of the turn after the merge. The extras give the hires in the order the reference filled them and the seats whose commander memory the turn writes.</para>
    /// <para>When to use: By the other overloads and by the replay tests of commander turns.</para>
    /// <para>Expected outcome: The new state, one report for each seat and the facts of the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match, in planning, after the standing orders were followed.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="merged">The merged orders in resolution order.</param>
    /// <param name="hexesLeftToBattle">The hexes whose melee and siege are left to a tactical battle.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="extras">The hires in order and the led seats.</param>
    internal static TurnResult ResolveMerged(MatchState state, GameMap map, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, IReadOnlySet<HexCell> hexesLeftToBattle, IRandomSources random, TurnExtras extras)
    {
        MatchState resolving = TurnLifecycle.BeginResolution(state);
        CombatLedger ledger = TurnCombat.Resolve(map, resolving, merged, random, hexesLeftToBattle);
        return Complete(resolving, map, merged, ledger, extras, random);
    }

    /// <summary>Runs everything after melee and builds the result.</summary>
    /// <remarks>
    /// <para>Purpose: The steps shared by the turn that never paused and the one that did: control, air bases, production, payroll, hires, the outcome, the intel, the reports and the commanders' memories.</para>
    /// <para>When to use: By <see cref="ResolveMerged(MatchState, GameMap, IReadOnlyList{ValueTuple{Owner, OrderSet}}, IReadOnlySet{HexCell}, IRandomSources, TurnExtras)"/> and <see cref="Finish"/>.</para>
    /// <para>Expected outcome: The new state and the turn's reports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="resolving">The state when the resolution began.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="merged">The merged orders in resolution order.</param>
    /// <param name="ledger">The ledger after melee.</param>
    /// <param name="extras">The hires in order and the led seats.</param>
    /// <param name="random">The random sources.</param>
    private static TurnResult Complete(MatchState resolving, GameMap map, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, CombatLedger ledger, TurnExtras extras, IRandomSources random)
    {
        IReadOnlyList<SeatHireOrder>? hiresInOrder = extras.HiresInOrder;
        ImmutableArray<FortificationReport> fortifications = FortificationCombat.Reports(ledger);
        (MatchState controlled, ImmutableArray<ControlChange> changes) = ControlResolution.Resolve(ledger.State, ledger.Traversed);
        ledger.State = controlled;
        InvalidAirBase.Remove(ledger);
        ledger.State = ServiceTracker.Apply(map, resolving, ledger, changes);
        AttritionResult weathered = WeatherAttrition.Run(map, ledger.State, resolving.TurnNumber, random);
        RepairResult repairs = UnitRepair.Run(map, weathered.State);
        (MatchState produced, ImmutableArray<ProductionReport> built) = ProductionPass.Run(map, repairs.State, random, repairs.Spent);
        (MatchState paid, ImmutableArray<Desertion> deserted) = Payroll.Run(map, produced, random);
        HireOutcome hires = HireFilling.Fill(map, paid, random, hiresInOrder);
        MatchState finished = ServiceTracker.Prune(TurnLifecycle.FinishTurn(hires.State, map)) with { FoughtThisTurn = [], BattlesThisTurn = 0 };
        ImmutableArray<SeatId> active = [.. finished.Seats.Where(seat => seat.IsActive && extras.LedSeats.Contains(seat.Id)).Select(seat => seat.Id)];
        Dictionary<SeatId, ImmutableArray<UnitId>> contacts = active.ToDictionary(seat => seat, seat => IntelRefresh.NewContacts(map, finished, seat));
        Dictionary<SeatId, ImmutableArray<UnitId>> watchers = finished.Seats.Where(seat => seat.IsActive && seat.Kind == SeatKind.Human && !extras.LedSeats.Contains(seat.Id)).ToDictionary(seat => seat.Id, seat => IntelRefresh.NewContacts(map, finished, seat.Id));
        MatchState known = OperationTurnFlow.AdvanceAfterTurn(map, IntelRefresh.Apply(map, finished, ledger.Traversed), extras.LedSeats);
        ImmutableArray<(SeatId Seat, CombatReport Report)> combat = [.. known.Seats.Select(seat => (seat.Id, CombatReports.For(map, ledger, fortifications, resolving, known, seat.Id)))];
        ImmutableArray<TurnReport> reports = Reports(map, known, new TurnParts(built, deserted, hires, changes, combat) { Repaired = repairs.Repaired, Weathered = weathered.Losses });
        MatchState reported = TurnMemoryWrites.WithContacts(known with { Seats = [.. known.Seats.Select(seat => seat with { LastTurn = reports.FirstOrDefault(report => report.Seat == seat.Id) })] }, watchers);
        var result = new TurnResult(reported, reports)
        {
            Playbacks = [.. combat.Select(row => new SeatPlayback(row.Seat, TurnPlaybacks.For(map, ledger, resolving, known, row.Seat, row.Report)))],
            FullPlayback = TurnPlaybacks.Full(ledger, resolving),
            SpentMissiles = [.. ledger.Launches.Select(launch => launch.Unit)],
        };
        if (active.IsEmpty)
        {
            return result;
        }

        (TurnFacts facts, TurnLossFacts loss) = TurnAftermath.Gather(ledger, resolving, merged, changes, active, [.. resolving.Seats.Where(seat => seat.IsActive && extras.LedSeats.Contains(seat.Id)).Select(seat => seat.Id)]);
        return result with { State = TurnMemoryWrites.Write(reported, resolving.TurnNumber, loss, contacts), Facts = facts };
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
                Repaired = [.. parts.Repaired.Where(row => row.Owner == owner)],
                Weathered = [.. parts.Weathered.Where(row => row.Owner == owner)],
            });
        }

        return reports.ToImmutable();
    }
}

/// <summary>The extras of a resolved turn.</summary>
/// <remarks>
/// <para>Purpose: Keeps the arguments of the turn's resolution short.</para>
/// <para>When to use: By <see cref="StrategicTurn"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="HiresInOrder">The hires in the order the reference filled them, or null for the usual order.</param>
/// <param name="LedSeats">The seats that a model leads.</param>
internal sealed record TurnExtras(IReadOnlyList<SeatHireOrder>? HiresInOrder, IReadOnlySet<SeatId> LedSeats);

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
internal sealed record TurnParts(ImmutableArray<ProductionReport> Built, ImmutableArray<Desertion> Deserted, HireOutcome Hires, ImmutableArray<ControlChange> Changes, ImmutableArray<(SeatId Seat, CombatReport Report)> Combat)
{
    /// <summary>Gets the units repaired this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat's report takes its own.</para>
    /// <para>When to use: By the report builder.</para>
    /// <para>Expected outcome: Every seat's repairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RepairedUnit> Repaired { get; init; } = [];

    /// <summary>Gets the units the weather wore down this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat's report takes its own.</para>
    /// <para>When to use: By the report builder.</para>
    /// <para>Expected outcome: Every seat's weather losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<WeatherStepLoss> Weathered { get; init; } = [];
}
