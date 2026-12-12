using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Production;

/// <summary>Runs the production of every controlled hex at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: Follows the reference's production pass. Each hex a seat controls adds its urban cells to its stored points, builds queue entries in order while the points last, refills an empty queue from its kept item, and pauses when it is not occupied, when every city cell is fortified, or when a unit would break the seat's cap.</para>
/// <para>When to use: Once at the end of each turn, after control is resolved.</para>
/// <para>Expected outcome: A new state and one report for each seat in seat order. New units form on the next turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProductionPass
{
    /// <summary>The most steps that one hex can take, as a guard against a loop that never ends.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the reference's guard.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: 10000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxLoopSteps = 10_000;

    /// <summary>Runs the pass.</summary>
    /// <remarks>
    /// <para>Purpose: Processes the controlled hexes in hex order and creates the new units after the last hex, in the order they were built.</para>
    /// <para>When to use: Once at the end of each turn.</para>
    /// <para>Expected outcome: The changed state and the reports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="random">The random sources.</param>
    public static (MatchState State, ImmutableArray<ProductionReport> Reports) Run(GameMap map, MatchState state, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Running production for turn {0}", state.TurnNumber);
        var pass = new PassRun(map, state, random);
        foreach ((HexCell hex, Owner owner) in state.Control)
        {
            if (owner.Seat is { } seat)
            {
                pass.ProcessHex(hex, seat);
            }
        }

        return pass.Finish();
    }

    /// <summary>The working state of one run.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the changing state, the unit counts of each seat and what each seat has built, so that the run can be split into small methods.</para>
    /// <para>When to use: Only by <see cref="Run"/>.</para>
    /// <para>Expected outcome: A mutable object that lives for one pass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class PassRun
    {
        /// <summary>The loaded map.</summary>
        /// <remarks>
        /// <para>Purpose: Gives costs, roles and cells.</para>
        /// <para>When to use: By the methods of the run.</para>
        /// <para>Expected outcome: The map.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly GameMap _map;

        /// <summary>The random sources.</summary>
        /// <remarks>
        /// <para>Purpose: Places fortifications.</para>
        /// <para>When to use: When a hex builds fortifications.</para>
        /// <para>Expected outcome: The sources.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly IRandomSources _random;

        /// <summary>The state as the hexes change it.</summary>
        /// <remarks>
        /// <para>Purpose: Production, credits and fortified cells are written here hex by hex.</para>
        /// <para>When to use: By the methods of the run.</para>
        /// <para>Expected outcome: The state so far.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private MatchState _state;

        /// <summary>The unit caps of the match.</summary>
        /// <remarks>
        /// <para>Purpose: Limits what a seat can hold.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: The caps for the game size.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly UnitCaps _caps;

        /// <summary>The hexes that hold a unit of each seat when the pass starts.</summary>
        /// <remarks>
        /// <para>Purpose: A hex is buildable under a unit, and the units of the pass are not created until the end.</para>
        /// <para>When to use: By the buildable test.</para>
        /// <para>Expected outcome: One set for each seat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly Dictionary<SeatId, HashSet<HexCell>> _unitHexes = [];

        /// <summary>The units each seat holds that are not mercenaries, by type.</summary>
        /// <remarks>
        /// <para>Purpose: Counts against the caps, and goes up as hexes build.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: A count for each seat and type that has one.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly Dictionary<(SeatId, UnitType), int> _counts = [];

        /// <summary>What each seat has built.</summary>
        /// <remarks>
        /// <para>Purpose: Becomes the reports.</para>
        /// <para>When to use: By the methods of the run.</para>
        /// <para>Expected outcome: One tally for each seat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly Dictionary<SeatId, Tally> _tallies = [];

        /// <summary>The units to create after the last hex.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the order in which units were built.</para>
        /// <para>When to use: By the spawn step and <see cref="Finish"/>.</para>
        /// <para>Expected outcome: Seat, type and hex of each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<(SeatId Seat, UnitType Type, HexCell Cell)> _pending = [];

        /// <summary>Starts a run.</summary>
        /// <remarks>
        /// <para>Purpose: Reads the units and the seats once.</para>
        /// <para>When to use: By <see cref="Run"/>.</para>
        /// <para>Expected outcome: A run ready to process hexes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="map">The loaded map.</param>
        /// <param name="state">The match state.</param>
        /// <param name="random">The random sources.</param>
        public PassRun(GameMap map, MatchState state, IRandomSources random)
        {
            _map = map;
            _state = state;
            _random = random;
            _caps = UnitCaps.ForSize(state.Settings.Size);
            foreach (MatchSeat seat in state.Seats)
            {
                _tallies[seat.Id] = new Tally();
                _unitHexes[seat.Id] = [.. state.Units.Where(unit => unit.Owner == Owner.Of(seat.Id)).Select(unit => unit.Cell)];
            }

            foreach (MatchUnit unit in state.Units.Where(unit => !unit.IsMercenary))
            {
                if (unit.Owner.Seat is { } owner)
                {
                    _counts[(owner, unit.Type)] = _counts.GetValueOrDefault((owner, unit.Type)) + 1;
                }
            }
        }

        /// <summary>Processes one controlled hex.</summary>
        /// <remarks>
        /// <para>Purpose: Skips hexes with no urban cells and no queue, pauses a hex that is not buildable, and builds on the others.</para>
        /// <para>When to use: For each hex in hex order.</para>
        /// <para>Expected outcome: The state holds the new queue, points and credits of the hex.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="hex">The strategic hex.</param>
        /// <param name="seat">The seat that controls it.</param>
        public void ProcessHex(HexCell hex, SeatId seat)
        {
            HexInfrastructure infra = _state.Infrastructure.GetValueOrDefault(hex);
            HexProduction production = _state.Production.GetValueOrDefault(hex) ?? new HexProduction([], 0, null);
            if (infra.UrbanCells <= 0 || (production.Queue.IsDefaultOrEmpty && production.KeepBuilding is null))
            {
                return;
            }

            bool border = _map.Hexes.TryGetValue(hex, out StrategicHex? strategic) && strategic.Role == HexRole.NeutralBorder;
            ImmutableArray<HexCell> fortifiable = Fortifications.FortifiableCells(_map, _state, hex, new HashSet<HexCell>());
            int fortifiableLeft = border ? 0 : fortifiable.Length;
            int points = production.StoredPoints + (border ? 0 : infra.UrbanCells);
            if (!IsBuildable(seat, hex))
            {
                PauseUnbuildable(hex, seat, production, points, fortifiableLeft);
                return;
            }

            HexRun run = Build(hex, seat, production, points, fortifiableLeft);
            Settle(hex, seat, run, fortifiable);
        }

        /// <summary>Tells whether a hex is buildable for a seat at the start of the pass.</summary>
        /// <remarks>
        /// <para>Purpose: A hex is buildable in the seat's home, under one of its units or with a fortified cell.</para>
        /// <para>When to use: By <see cref="ProcessHex"/>.</para>
        /// <para>Expected outcome: True when the seat may produce on the hex.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="seat">The seat.</param>
        /// <param name="hex">The strategic hex.</param>
        private bool IsBuildable(SeatId seat, HexCell hex) =>
            _state.Seats.First(candidate => candidate.Id == seat).Home.Hexes.Contains(hex) || _unitHexes[seat].Contains(hex) || Fortifications.FortifiedCount(_state, hex) > 0;

        /// <summary>Pauses a hex that is not buildable.</summary>
        /// <remarks>
        /// <para>Purpose: The queue stays as it is and its points are lost, because it paused for at least the occupation reason.</para>
        /// <para>When to use: By <see cref="ProcessHex"/>.</para>
        /// <para>Expected outcome: The hex has no stored points and its pause is recorded.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="hex">The strategic hex.</param>
        /// <param name="seat">The seat that controls it.</param>
        /// <param name="production">What the hex had in production.</param>
        /// <param name="points">The points that the hex would have.</param>
        /// <param name="fortifiableLeft">The cells that can still be fortified.</param>
        private void PauseUnbuildable(HexCell hex, SeatId seat, HexProduction production, int points, int fortifiableLeft)
        {
            QueueItem? next = production.Queue.IsDefaultOrEmpty ? production.KeepBuilding : production.Queue[0].Item;
            ImmutableArray<QueuePauseReason> reasons = Reasons(seat, next, fortifiableLeft);
            _state = _state.WithProduction(hex, production with { StoredPoints = reasons.IsEmpty ? points : 0 });
            Record(seat, hex, reasons);
        }

        /// <summary>Lists why the queue of a hex that is not buildable pauses.</summary>
        /// <remarks>
        /// <para>Purpose: Ports the reference's list of pause reasons in its order.</para>
        /// <para>When to use: When a hex is not buildable.</para>
        /// <para>Expected outcome: Occupation, then all cells fortified, then unit cap, as they apply. Nothing without a next item.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="seat">The seat.</param>
        /// <param name="next">The next item to build, or null.</param>
        /// <param name="fortifiableLeft">The cells that can still be fortified.</param>
        private ImmutableArray<QueuePauseReason> Reasons(SeatId seat, QueueItem? next, int fortifiableLeft)
        {
            if (next is not { } item)
            {
                return [];
            }

            ImmutableArray<QueuePauseReason>.Builder reasons = ImmutableArray.CreateBuilder<QueuePauseReason>();
            reasons.Add(QueuePauseReason.Occupation);
            if (item == QueueItem.Fortification && fortifiableLeft <= 0)
            {
                reasons.Add(QueuePauseReason.AllCellsFortified);
            }

            if (BuildRules.UnitTypeOf(item) is { } type && _counts.GetValueOrDefault((seat, type)) >= _caps.For(type))
            {
                reasons.Add(QueuePauseReason.UnitCap);
            }

            return reasons.ToImmutable();
        }

        /// <summary>Records a pause for a seat.</summary>
        /// <remarks>
        /// <para>Purpose: Remembers the hexes that paused, so that the report can tell the new ones.</para>
        /// <para>When to use: When a queue paused.</para>
        /// <para>Expected outcome: Nothing for an empty list of reasons.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="seat">The seat.</param>
        /// <param name="hex">The strategic hex.</param>
        /// <param name="reasons">The reasons.</param>
        private void Record(SeatId seat, HexCell hex, ImmutableArray<QueuePauseReason> reasons)
        {
            if (!reasons.IsEmpty)
            {
                _tallies[seat].Pauses.Add(new QueuePause(hex, reasons));
            }
        }

        /// <summary>Spends the points of a hex on its queue.</summary>
        /// <remarks>
        /// <para>Purpose: Builds entries in order while the points last, refilling an empty queue from the kept item, and stops at a pause.</para>
        /// <para>When to use: By <see cref="ProcessHex"/> for a buildable hex.</para>
        /// <para>Expected outcome: The queue, points and results of the hex.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="hex">The strategic hex.</param>
        /// <param name="seat">The seat that controls it.</param>
        /// <param name="production">What the hex had in production.</param>
        /// <param name="points">The points available.</param>
        /// <param name="fortifiableLeft">The cells that can still be fortified.</param>
        private HexRun Build(HexCell hex, SeatId seat, HexProduction production, int points, int fortifiableLeft)
        {
            var run = new HexRun(production, points, fortifiableLeft);
            MapRules rules = _map.Profile.Rules;
            ImmutableArray<QueueItem> available = BuildRules.AvailableItems(_map, _state, hex, new HashSet<HexCell>());
            Dictionary<UnitType, int> simulated = Enum.GetValues<UnitType>().ToDictionary(type => type, type => _counts.GetValueOrDefault((seat, type)));
            for (int step = 0; step < MaxLoopSteps; step++)
            {
                if (run.Queue.Count == 0)
                {
                    if (!Refill(run, available, rules))
                    {
                        break;
                    }

                    continue;
                }

                if (!SpendFirst(run, rules, simulated))
                {
                    break;
                }
            }

            return run;
        }

        /// <summary>Fills an empty queue from the kept item.</summary>
        /// <remarks>
        /// <para>Purpose: A kept item that the hex can no longer build is cleared, and any other becomes an entry with as many builds as the points allow, from 1 to 99.</para>
        /// <para>When to use: When the queue of the run is empty.</para>
        /// <para>Expected outcome: True when an entry was added.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="run">The run of the hex.</param>
        /// <param name="available">What the hex can build.</param>
        /// <param name="rules">The rules of the map.</param>
        private static bool Refill(HexRun run, ImmutableArray<QueueItem> available, MapRules rules)
        {
            if (run.Keep is not { } keep)
            {
                return false;
            }

            if (!available.Contains(keep))
            {
                run.Keep = null;
                return false;
            }

            int cost = BuildRules.ItemCost(rules, keep);
            int count = cost <= 0 ? 1 : Math.Clamp(run.Points / cost, 1, BuildRules.MaxEntryCount);
            run.Queue.Add(new Entry(keep, count));
            return true;
        }

        /// <summary>Spends points on the first entry of the queue.</summary>
        /// <remarks>
        /// <para>Purpose: Builds fortifications, credits or units as the points, the remaining cells and the caps allow.</para>
        /// <para>When to use: When the queue of the run has an entry.</para>
        /// <para>Expected outcome: True when something was built and the loop can go on.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="run">The run of the hex.</param>
        /// <param name="rules">The rules of the map.</param>
        /// <param name="simulated">The unit counts of the seat as this hex sees them.</param>
        private bool SpendFirst(HexRun run, MapRules rules, Dictionary<UnitType, int> simulated)
        {
            Entry entry = run.Queue[0];
            int cost = BuildRules.ItemCost(rules, entry.Item);
            int built;
            switch (entry.Item)
            {
                case QueueItem.Fortification:
                    if (run.FortifiableLeft <= 0)
                    {
                        run.FortificationPaused = true;
                        return false;
                    }

                    built = cost <= 0 ? 0 : Math.Max(0, Math.Min(entry.Count, Math.Min(run.Points / cost, run.FortifiableLeft)));
                    run.FortifiableLeft -= built;
                    run.Fortifications += built;
                    break;
                case QueueItem.Credits:
                    built = cost <= 0 ? 0 : Math.Max(0, Math.Min(entry.Count, run.Points / cost));
                    run.Credits += built * BuildRules.CreditsPerItem;
                    break;
                default:
                    UnitType type = BuildRules.UnitTypeOf(entry.Item) ?? UnitType.Infantry;
                    int current = simulated[type];
                    int max = _caps.For(type);
                    if (current >= max)
                    {
                        run.CapBlocked = type;
                        return false;
                    }

                    built = cost <= 0 || run.Points < cost ? 0 : Math.Min(entry.Count, Math.Min(run.Points / cost, max - current));
                    simulated[type] = current + Math.Max(0, built);
                    run.Spawned.AddRange(Enumerable.Repeat(type, Math.Max(0, built)));
                    break;
            }

            if (built <= 0)
            {
                return false;
            }

            run.Points -= built * cost;
            run.Queue[0] = entry with { Count = entry.Count - built };
            if (run.Queue[0].Count <= 0)
            {
                run.LastDepleted = entry.Item;
                run.Queue.RemoveAt(0);
            }

            return true;
        }

        /// <summary>Writes the result of a hex into the state.</summary>
        /// <remarks>
        /// <para>Purpose: Stores the new queue, points and kept item, fortifies the cells, adds the credits, records the pause and queues the units.</para>
        /// <para>When to use: After the build loop of a hex.</para>
        /// <para>Expected outcome: The state changes for this hex only.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="hex">The strategic hex.</param>
        /// <param name="seat">The seat that controls it.</param>
        /// <param name="run">The run of the hex.</param>
        /// <param name="fortifiable">The cells that could be fortified.</param>
        private void Settle(HexCell hex, SeatId seat, HexRun run, ImmutableArray<HexCell> fortifiable)
        {
            ImmutableArray<QueuePauseReason>.Builder reasons = ImmutableArray.CreateBuilder<QueuePauseReason>();
            if (run.FortificationPaused)
            {
                reasons.Add(QueuePauseReason.AllCellsFortified);
            }

            if (run.CapBlocked is not null)
            {
                reasons.Add(QueuePauseReason.UnitCap);
            }

            QueueItem? keep = run.Keep is null ? null : run.Queue.Count > 0 ? run.Queue[^1].Item : run.LastDepleted ?? run.Keep;
            ImmutableArray<QueueEntry> queue = [.. run.Queue.Select(entry => new QueueEntry(entry.Item, entry.Count))];
            _state = _state.WithProduction(hex, new HexProduction(queue, reasons.Count > 0 ? 0 : Math.Max(0, run.Points), keep));
            Tally tally = _tallies[seat];
            if (run.Fortifications > 0)
            {
                ImmutableArray<HexCell> picked = FortificationPlacement.Pick(_random, _state.Seed, _state.TurnNumber, hex, fortifiable, run.Fortifications);
                ImmutableSortedSet<HexCell> existing = _state.FortifiedCells.GetValueOrDefault(hex) ?? [];
                _state = _state with { FortifiedCells = _state.FortifiedCells.SetItem(hex, existing.Union(picked)) };
                tally.Fortifications += picked.Length;
            }

            if (run.Credits > 0)
            {
                _state = _state with { Seats = [.. _state.Seats.Select(candidate => candidate.Id == seat ? candidate with { Credits = candidate.Credits + run.Credits } : candidate)] };
                tally.Credits += run.Credits;
            }

            Record(seat, hex, reasons.ToImmutable());
            Spawn(hex, seat, run, tally);
            if (run.CapBlocked is { } blocked)
            {
                tally.Caps.Add(blocked);
            }
        }

        /// <summary>Queues the units that a hex built.</summary>
        /// <remarks>
        /// <para>Purpose: A unit is built only while the seat is below its cap, and the seat's count goes up at once, so that the next hex sees it.</para>
        /// <para>When to use: After a hex has settled.</para>
        /// <para>Expected outcome: The units wait in the pending list.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="hex">The strategic hex.</param>
        /// <param name="seat">The seat.</param>
        /// <param name="run">The run of the hex.</param>
        /// <param name="tally">What the seat has built.</param>
        private void Spawn(HexCell hex, SeatId seat, HexRun run, Tally tally)
        {
            foreach (UnitType type in run.Spawned)
            {
                int current = _counts.GetValueOrDefault((seat, type));
                if (current >= _caps.For(type))
                {
                    tally.Caps.Add(type);
                    continue;
                }

                _counts[(seat, type)] = current + 1;
                _pending.Add((seat, type, hex));
                tally.Built[type] = tally.Built.GetValueOrDefault(type) + 1;
            }
        }

        /// <summary>Forms the new units and makes the reports.</summary>
        /// <remarks>
        /// <para>Purpose: Gives each unit the next ID and display number of its seat and type, a birth origin, the next turn as its formed turn, and a hold fire order for a missile.</para>
        /// <para>When to use: After the last hex.</para>
        /// <para>Expected outcome: The final state and the reports in seat order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public (MatchState State, ImmutableArray<ProductionReport> Reports) Finish()
        {
            MatchState current = _state;
            foreach ((SeatId seat, UnitType type, HexCell cell) in _pending)
            {
                MatchSeat owner = current.Seats.First(candidate => candidate.Id == seat);
                (UnitId id, int display, MatchSeat changed) = owner.NextUnit(type);
                var unit = new MatchUnit(id, Owner.Of(seat), cell, BirthOriginSelection.Select(_map, cell, current.Seed, id), display) { FormedTurn = current.TurnNumber + 1 };
                current = current with
                {
                    Seats = [.. current.Seats.Select(candidate => candidate.Id == seat ? changed : candidate)],
                    Units = current.Units.Add(unit),
                };
                if (type == UnitType.Missile)
                {
                    current = current with { StandingOrders = current.StandingOrders.SetItem(id, NewUnitOrders.HoldFire(id, Owner.Of(seat), cell, current.TurnNumber)) };
                }
            }

            ImmutableArray<ProductionReport>.Builder reports = ImmutableArray.CreateBuilder<ProductionReport>();
            ImmutableArray<MatchSeat>.Builder seats = ImmutableArray.CreateBuilder<MatchSeat>();
            foreach (MatchSeat seat in current.Seats)
            {
                Tally tally = _tallies[seat.Id];
                ImmutableArray<QueuePause> pauses = [.. tally.Pauses.OrderBy(pause => pause.Cell)];
                reports.Add(new ProductionReport(
                    seat.Id,
                    tally.Built.ToImmutableSortedDictionary(),
                    [.. tally.Caps.Order()],
                    tally.Fortifications,
                    tally.Credits,
                    [.. pauses.Where(pause => !seat.PausedQueues.Contains(pause.Cell))]));
                seats.Add(seat with { PausedQueues = [.. pauses.Select(pause => pause.Cell)] });
            }

            return (current with { Seats = seats.ToImmutable() }, reports.ToImmutable());
        }
    }

    /// <summary>One line of a queue as it is worked on.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the loop change a count in place.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: An immutable value that the loop replaces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Item">The item.</param>
    /// <param name="Count">How many are left.</param>
    private readonly record struct Entry(QueueItem Item, int Count);

    /// <summary>The working data of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Collects what the build loop changes for the hex.</para>
    /// <para>When to use: By the build loop and the step that settles a hex.</para>
    /// <para>Expected outcome: A mutable object that lives for one hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class HexRun
    {
        /// <summary>Starts the working data of a hex.</summary>
        /// <remarks>
        /// <para>Purpose: Copies the queue and the kept item.</para>
        /// <para>When to use: At the start of the build loop.</para>
        /// <para>Expected outcome: Working data equal to what the hex had.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="production">What the hex had in production.</param>
        /// <param name="points">The points available.</param>
        /// <param name="fortifiableLeft">The cells that can still be fortified.</param>
        public HexRun(HexProduction production, int points, int fortifiableLeft)
        {
            Queue = [.. production.Queue.Select(entry => new Entry(entry.Item, entry.Count))];
            Keep = production.KeepBuilding;
            Points = points;
            FortifiableLeft = fortifiableLeft;
        }

        /// <summary>The entries still to build.</summary>
        /// <remarks>
        /// <para>Purpose: The queue as the loop works on it.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: The entries in order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<Entry> Queue { get; }

        /// <summary>The kept item.</summary>
        /// <remarks>
        /// <para>Purpose: Refills the queue, and is cleared when the hex cannot build it.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: The item or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public QueueItem? Keep { get; set; }

        /// <summary>The points left.</summary>
        /// <remarks>
        /// <para>Purpose: Goes down as items are built.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: A number that is not negative.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Points { get; set; }

        /// <summary>The cells that can still be fortified.</summary>
        /// <remarks>
        /// <para>Purpose: Limits fortifications.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: A number that is not negative.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int FortifiableLeft { get; set; }

        /// <summary>The cells to fortify.</summary>
        /// <remarks>
        /// <para>Purpose: Counts the fortifications that were paid for.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: A number.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Fortifications { get; set; }

        /// <summary>The credits to add.</summary>
        /// <remarks>
        /// <para>Purpose: Counts the credits that were paid for.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: A number.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Credits { get; set; }

        /// <summary>The unit types to build, in order.</summary>
        /// <remarks>
        /// <para>Purpose: Becomes the new units.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: One entry for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<UnitType> Spawned { get; } = [];

        /// <summary>The last item that was used up.</summary>
        /// <remarks>
        /// <para>Purpose: Confirms the kept item when the queue ends empty.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: The item or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public QueueItem? LastDepleted { get; set; }

        /// <summary>Whether a fortification found no cell left.</summary>
        /// <remarks>
        /// <para>Purpose: Pauses the queue.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: True after such a step.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool FortificationPaused { get; set; }

        /// <summary>The unit type whose cap stopped the loop.</summary>
        /// <remarks>
        /// <para>Purpose: Pauses the queue.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: The type or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public UnitType? CapBlocked { get; set; }
    }

    /// <summary>What one seat built in the pass.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes the seat's report.</para>
    /// <para>When to use: By the run.</para>
    /// <para>Expected outcome: A mutable object that lives for one pass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Tally
    {
        /// <summary>Units built by type.</summary>
        /// <remarks>
        /// <para>Purpose: Counts the built units.</para>
        /// <para>When to use: By the spawn step.</para>
        /// <para>Expected outcome: One entry for each type built.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Dictionary<UnitType, int> Built { get; } = [];

        /// <summary>Types stopped by a cap.</summary>
        /// <remarks>
        /// <para>Purpose: Reports the caps that were reached.</para>
        /// <para>When to use: By the build loop.</para>
        /// <para>Expected outcome: A set of types.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public HashSet<UnitType> Caps { get; } = [];

        /// <summary>Cells fortified.</summary>
        /// <remarks>
        /// <para>Purpose: Counts fortifications.</para>
        /// <para>When to use: When a hex fortifies.</para>
        /// <para>Expected outcome: A number.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Fortifications { get; set; }

        /// <summary>Credits added.</summary>
        /// <remarks>
        /// <para>Purpose: Counts credits.</para>
        /// <para>When to use: When a hex adds credits.</para>
        /// <para>Expected outcome: A number.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Credits { get; set; }

        /// <summary>The queues that paused.</summary>
        /// <remarks>
        /// <para>Purpose: Becomes the new pause list and the seat's paused queues.</para>
        /// <para>When to use: When a queue pauses.</para>
        /// <para>Expected outcome: One entry for each paused hex.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<QueuePause> Pauses { get; } = [];
    }
}
