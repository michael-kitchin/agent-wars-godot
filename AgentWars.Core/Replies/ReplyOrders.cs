using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Turns the rows of a final reply into the orders a seat plays.</summary>
/// <remarks>
/// <para>Purpose: Ports the strategic part of <c>applyParsedRequestOrders</c>: the standing orders' own moves and attacks, the last of two rows for a unit, the checks that give each refusal its reason, the long moves that become marches, the defend posts that move with their unit, and the marks that say the commander was consulted.</para>
/// <para>When to use: Once for each final reply of a strategic consultation, after <see cref="ReplyApplication.ApplyRows"/> and <see cref="ReplyApplication.ApplyChoices"/>. Battles come with a later milestone and are not handled here.</para>
/// <para>Expected outcome: A <see cref="ReplyOutcome"/>. The workspace holds every change the reply made to the seat's own part of the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplyOrders
{
    /// <summary>Builds the outcome of a final reply.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the steps in the reference's order, because a reason can depend on an earlier step and the reasons are listed in the order they arose.</para>
    /// <para>When to use: Once for each final reply.</para>
    /// <para>Expected outcome: The orders that passed and the reasons for the rest.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing, and an argument exception when the gates say a battle.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reply">The final reply as read.</param>
    /// <param name="effects">What applying its rows gave.</param>
    /// <param name="choices">What applying its choices gave.</param>
    /// <param name="gates">Which parts the consultation may apply.</param>
    public static ReplyOutcome Build(ConsultWorkspace workspace, ParsedReply reply, ReplyRowEffects effects, ReplyChoices choices, ReplyGates gates)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(reply);
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(gates);
        if (gates.Tactical)
        {
            throw new ArgumentException("Battles come with a later milestone.", nameof(gates));
        }

        var run = new Run(workspace, reply, effects, gates);
        List<string> reasons = [.. choices.DropReasons];
        run.GenerateStanding();
        run.Missiles(reasons);
        run.Duplicates(reasons);
        run.Merge();
        run.CheckMoves(reasons);
        run.AfterMoves();
        run.CheckRanged(reasons);
        run.Ferries(reasons);
        reasons.AddRange(ReplyApplication.ApplyMemoryAndTarget(workspace, reply, gates));
        ReplyApplication.MarkDone(workspace, reply);
        run.AirDrops(reasons);
        return run.Outcome(reasons, choices.StoredSubscriptions);
    }

    /// <summary>Keeps the attacks the engine chose for the seat, once its plan is stored.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>storeConsultedPlan</c> and <c>commitPlanAttackPicks</c>. The picks say which attacks are the engine's, so a change of spared sides can find them later.</para>
    /// <para>When to use: After a consultation that succeeded and whose plan the host kept.</para>
    /// <para>Expected outcome: The seat's planned attacks in the workspace are the outcome's picks.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="outcome">The outcome of the reply.</param>
    public static void StoreConsultedPlan(ConsultWorkspace workspace, ReplyOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(outcome);
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { PlannedAttacks = outcome.AttackPicks } }));
    }

    private sealed class Run
    {
        private readonly ConsultWorkspace _workspace;
        private readonly ParsedReply _reply;
        private readonly ReplyRowEffects _effects;
        private readonly ReplyGates _gates;
        private readonly List<string> _held = [];
        private readonly HashSet<string> _converted = new(StringComparer.Ordinal);
        private List<UnitCellRow> _llmMoves = [];
        private List<UnitCellRow> _llmRanged = [];
        private List<AirStrikeRow> _llmStrikes = [];
        private List<UnitCellRow> _llmFerries = [];
        private List<UnitCellRow> _llmDrops = [];
        private List<OrderEntry.Embark> _llmEmbarks = [];
        private List<UnitCellRow> _llmMissiles = [];
        private List<UnitCellRow> _mergedMoves = [];
        private OrderSet _standing = OrderSet.Empty;
        private MergedAttacks _attacks = new([], [], []);
        private readonly List<UnitMove> _validMoves = [];
        private readonly List<(string Unit, HexCell To)> _validModelMoves = [];
        private ImmutableArray<FerryOrder> _ferries = [];

        public Run(ConsultWorkspace workspace, ParsedReply reply, ReplyRowEffects effects, ReplyGates gates)
        {
            _workspace = workspace;
            _reply = reply;
            _effects = effects;
            _gates = gates;
        }

        private SeatId Seat => _workspace.Seat;

        public void GenerateStanding()
        {
            if (!_gates.OrdersEnabled)
            {
                return;
            }

            GeneratedOrders generated = StandingOrderActions.Generate(_workspace.Map, PlanState.Of(_workspace), Owner.Of(Seat));
            PlanState.KeepOrders(_workspace, generated.State);
            _standing = generated.Orders;
        }

        public void Missiles(List<string> reasons)
        {
            List<UnitCellRow> accepted = [];
            foreach (UnitCellRow row in _reply.Missiles)
            {
                string? refusal = UnitId.TryParse(row.Unit) is { } id ? Orders.FireRules.Check(_workspace.Map, _workspace.State, Seat, new MissileLaunch(id, row.Cell)) : $"Unit not found: {row.Unit}";
                if (refusal is not null)
                {
                    reasons.Add(refusal);
                    continue;
                }

                accepted.Add(row);
            }

            reasons.AddRange(ReplyDuplicates.Discarded(accepted, row => row.Unit).Select(unit => $"Duplicate missile launch for {Label(unit)}"));
            _llmMissiles = ReplyDuplicates.KeepLast(accepted, row => row.Unit);
        }

        public void Duplicates(List<string> reasons)
        {
            List<UnitCellRow> moves = [.. _effects.Moves];
            List<UnitCellRow> ranged = [.. _effects.RangedAttacks];
            List<AirStrikeRow> strikes = [.. _reply.AirStrikes];
            List<UnitCellRow> ferries = [.. _reply.Ferries];
            List<UnitCellRow> drops = [.. _reply.AirDrops];
            List<OrderEntry.Embark> embarks = [.. _effects.Embarks];
            reasons.AddRange(ReplyDuplicates.Discarded(moves, row => row.Unit).Select(unit => $"Duplicate order for {Label(unit)}"));
            reasons.AddRange(ReplyDuplicates.Discarded(ranged, row => row.Unit).Select(unit => $"Duplicate ranged for {Label(unit)}"));
            reasons.AddRange(ReplyDuplicates.Discarded(strikes, row => row.Unit).Select(unit => $"Duplicate air strike for {Label(unit)}"));
            reasons.AddRange(ReplyDuplicates.Discarded(ferries, row => row.Unit).Select(unit => $"Duplicate ferry for {Label(unit)}"));
            reasons.AddRange(ReplyDuplicates.Discarded(drops, row => row.Unit).Select(unit => $"Duplicate air drop for {Label(unit)}"));
            reasons.AddRange(ReplyDuplicates.Discarded(embarks, row => row.Unit).Select(unit => $"Duplicate embark for {Label(unit)}"));
            _llmMoves = ReplyDuplicates.KeepLast(moves, row => row.Unit);
            _llmRanged = ReplyDuplicates.KeepLast(ranged, row => row.Unit);
            _llmStrikes = ReplyDuplicates.KeepLast(strikes, row => row.Unit);
            _llmFerries = ReplyDuplicates.KeepLast(ferries, row => row.Unit);
            _llmDrops = ReplyDuplicates.KeepLast(drops, row => row.Unit);
            _llmEmbarks = ReplyDuplicates.KeepLast(embarks, row => row.Unit);
        }

        public void Merge()
        {
            HashSet<string> modelUnits = [.. _llmMoves.Select(row => row.Unit)];
            _mergedMoves = [.. _standing.Moves.Where(move => !modelUnits.Contains(move.Unit.ToString())).Select(move => new UnitCellRow(move.Unit.ToString(), move.To)), .. _llmMoves];
            var model = new OrderSet
            {
                RangedAttacks = [.. _llmRanged.Select(row => (Id(row.Unit), row.Cell)).Where(pair => pair.Item1 is not null).Select(pair => new RangedAttack(pair.Item1!.Value, pair.Cell))],
                AirStrikes = [.. _llmStrikes.Select(row => (Id(row.Unit), row)).Where(pair => pair.Item1 is not null).Select(pair => new AirStrike(pair.Item1!.Value, pair.row.Cell, pair.row.TargetType))],
            };
            HashSet<UnitId> carriers = [.. _llmFerries.Concat(_llmDrops).Select(row => Id(row.Unit)).OfType<UnitId>()];
            _attacks = TempoRuleAttacks.Merge(_workspace.Map, PlanState.Of(_workspace), Seat, _standing, model, carriers);
        }

        public void CheckMoves(List<string> reasons)
        {
            HashSet<string> modelUnits = [.. _llmMoves.Select(row => row.Unit)];
            HashSet<string> standingUnits = [.. _standing.Moves.Select(move => move.Unit.ToString())];
            HashSet<string> invalidStanding = new(StringComparer.Ordinal);
            HashSet<string> seen = new(StringComparer.Ordinal);
            foreach (UnitCellRow order in _mergedMoves)
            {
                string label = Label(order.Unit);
                if (seen.Contains(order.Unit))
                {
                    reasons.Add($"Duplicate order for {label}");
                    continue;
                }

                MatchUnit? at = _workspace.View.State.Units.FirstOrDefault(unit => string.Equals(unit.Id.ToString(), order.Unit, StringComparison.Ordinal));
                if (at is not null && at.Cell == order.Cell)
                {
                    _held.Add($"{label} -> {order.Cell}: {AiOrderChecks.AlreadyArrived}");
                    seen.Add(order.Unit);
                    continue;
                }

                string? refusal = AiOrderChecks.Move(_workspace.Map, _workspace.View.State, Seat, order.Unit, order.Cell);
                if (refusal is null)
                {
                    Accept(order, modelUnits.Contains(order.Unit));
                    seen.Add(order.Unit);
                    continue;
                }

                bool fromModel = modelUnits.Contains(order.Unit);
                if (!fromModel && standingUnits.Contains(order.Unit) && refusal == AiOrderChecks.InvalidDistance)
                {
                    invalidStanding.Add(order.Unit);
                    continue;
                }

                HexCell? first = _gates.OrdersEnabled && fromModel ? ExplicitMoveMarch.TryConvert(_workspace, order.Unit, order.Cell, refusal) : null;
                if (first is { } step)
                {
                    _validMoves.Add(new UnitMove(Id(order.Unit)!.Value, step));
                    seen.Add(order.Unit);
                    _converted.Add(order.Unit);
                    continue;
                }

                reasons.Add($"{label} -> {order.Cell}: {refusal}");
            }

            if (_gates.OrdersEnabled)
            {
                foreach (string unit in invalidStanding)
                {
                    StandingOrderRows.Cancel(_workspace, unit);
                }
            }
        }

        public void AfterMoves()
        {
            if (!_gates.OrdersEnabled)
            {
                return;
            }

            HashSet<string> skip = [.. _effects.StandingOrderUnits, .. _converted];
            DefendPostMoves.Apply(_workspace, _validModelMoves, skip);
            OperationRelease.Apply(_workspace);
        }

        public void CheckRanged(List<string> reasons)
        {
            Dictionary<string, HexCell> movedTo = [];
            foreach (UnitCellRow row in _llmMoves)
            {
                movedTo[row.Unit] = row.Cell;
            }

            HashSet<UnitId> seen = [];
            List<RangedAttack> kept = [];
            foreach (RangedAttack row in _attacks.Ranged)
            {
                if (seen.Contains(row.Unit))
                {
                    reasons.Add($"Duplicate ranged for {Label(row.Unit)}");
                    continue;
                }

                string? refusal = AiOrderChecks.Ranged(_workspace.View, _workspace.View.State, Seat, row.Unit.ToString(), row.Target);
                if (refusal is null)
                {
                    kept.Add(row);
                    seen.Add(row.Unit);
                    continue;
                }

                if (refusal == "Target out of range" && movedTo.TryGetValue(row.Unit.ToString(), out HexCell destination) && destination == row.Target)
                {
                    continue;
                }

                reasons.Add($"Ranged {Label(row.Unit)} -> {row.Target}: {refusal}");
            }

            _keptRanged = [.. kept];
        }

        private ImmutableArray<RangedAttack> _keptRanged = [];

        public void Ferries(List<string> reasons)
        {
            ImmutableArray<FerryOrder> model = [.. _llmFerries.Select(row => (Id(row.Unit), row.Cell)).Where(pair => pair.Item1 is not null).Select(pair => new FerryOrder(pair.Item1!.Value, pair.Cell))];
            HashSet<UnitId> striking = [.. _attacks.Strikes.Select(strike => strike.Unit)];
            HashSet<UnitId> dropping = [.. _llmDrops.Select(row => Id(row.Unit)).OfType<UnitId>()];
            (ImmutableArray<FerryOrder> ferries, ImmutableArray<string> dropped) = TempoRuleFerries.Build(_workspace.Map, PlanState.Of(_workspace), Seat, model, striking, dropping, Label);
            _ferries = ferries;
            reasons.AddRange(dropped);
        }

        private ImmutableArray<AirDropOrder> _drops = [];

        public void AirDrops(List<string> reasons)
        {
            List<AirDropOrder> kept = [];
            foreach (UnitCellRow drop in _llmDrops)
            {
                string? refusal = Id(drop.Unit) is { } id ? AirRules.Check(_workspace.Map, _workspace.State, Seat, new AirDropOrder(id, drop.Cell)) : $"Unit not found: {drop.Unit}";
                if (refusal is not null)
                {
                    reasons.Add($"Air drop {Label(drop.Unit)}: {refusal}");
                    continue;
                }

                kept.Add(new AirDropOrder(Id(drop.Unit)!.Value, drop.Cell));
            }

            _drops = [.. kept];
        }

        public ReplyOutcome Outcome(List<string> reasons, int subscriptions)
        {
            var orders = new OrderSet
            {
                Boardings = [.. _llmEmbarks.Select(row => (Id(row.Unit), Id(row.Ship))).Where(pair => pair.Item1 is not null && pair.Item2 is not null).Select(pair => new BoardingOrder(pair.Item1!.Value, pair.Item2!.Value))],
                Moves = [.. _validMoves],
                RangedAttacks = _keptRanged,
                AirStrikes = _attacks.Strikes,
                Ferries = _ferries,
                AirDrops = _drops,
                MissileLaunches = [.. _llmMissiles.Select(row => (Id(row.Unit), row.Cell)).Where(pair => pair.Item1 is not null).Select(pair => new MissileLaunch(pair.Item1!.Value, pair.Cell))],
            };
            return new ReplyOutcome(orders, _reply.Strategy, _reply.Propaganda, [.. reasons], [.. _held], [.. _converted.Select(Id).OfType<UnitId>()], _attacks.Picks, subscriptions);
        }

        private void Accept(UnitCellRow order, bool fromModel)
        {
            _validMoves.Add(new UnitMove(Id(order.Unit)!.Value, order.Cell));
            if (fromModel)
            {
                _validModelMoves.Add((order.Unit, order.Cell));
            }
        }

        private string Label(UnitId unit) => AiOrderChecks.Label(_workspace.View.State, unit.ToString());

        private string Label(string unit) => AiOrderChecks.Label(_workspace.View.State, unit);

        private static UnitId? Id(string text) => UnitId.TryParse(text);
    }
}
