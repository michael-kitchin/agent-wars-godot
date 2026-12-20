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
/// <para>When to use: Once for each final reply of a strategic consultation, after <see cref="ReplyApplication.ApplyRows"/> and <see cref="ReplyApplication.ApplyChoices"/>. A reply in a battle is handed to <c>BattleReplyOrders</c>.</para>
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
    /// <para>Exceptions: An argument null exception when an argument is missing, and an invalid operation exception when the gates say a battle and the workspace holds none.</para>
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
            return BattleReplyOrders.Build(workspace, reply, effects, choices, gates);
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
        ReplyApplication.MarkDone(workspace, reply, gates.SeenMessageIds);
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

    /// <summary>Holds the state of one pass over a final reply while its steps run in order.</summary>
    /// <remarks>
    /// <para>Purpose: The steps of the reference's <c>applyParsedRequestOrders</c> pass their results to each other, such as the rows left after duplicates and the moves that passed their checks, so this class keeps them in fields instead of long argument lists.</para>
    /// <para>When to use: <see cref="Build"/> makes one for each reply and calls its steps in the reference's order.</para>
    /// <para>Expected outcome: After the last step, <see cref="Outcome"/> turns the fields into a <see cref="ReplyOutcome"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Run
    {
        /// <summary>The consultation's workspace, which the steps read and change.</summary>
        /// <remarks>
        /// <para>Purpose: Gives every step the map, the state as the seat sees it and the place where standing-order changes are kept.</para>
        /// <para>When to use: Read by all steps.</para>
        /// <para>Expected outcome: Set once by the constructor and never replaced.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ConsultWorkspace _workspace;

        /// <summary>The final reply as read.</summary>
        /// <remarks>
        /// <para>Purpose: Supplies the strike, ferry, drop and missile rows and the strategy and propaganda text.</para>
        /// <para>When to use: Read by the steps that take those rows and by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: Set once by the constructor and never replaced.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ParsedReply _reply;

        /// <summary>What applying the rows of the reply gave.</summary>
        /// <remarks>
        /// <para>Purpose: Supplies the moves, ranged attacks and embark orders that the row step collected, and the units that got a standing order from the reply.</para>
        /// <para>When to use: Read by <see cref="Duplicates"/> and <see cref="AfterMoves"/>.</para>
        /// <para>Expected outcome: Set once by the constructor and never replaced.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ReplyRowEffects _effects;

        /// <summary>Which parts of the reply this consultation may apply.</summary>
        /// <remarks>
        /// <para>Purpose: Switches off the standing-order steps when the consultation does not take orders.</para>
        /// <para>When to use: Read by the steps that touch standing orders.</para>
        /// <para>Expected outcome: Set once by the constructor and never replaced.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ReplyGates _gates;

        /// <summary>Descriptions of moves that were held because the unit is already on the hex.</summary>
        /// <remarks>
        /// <para>Purpose: Lets the outcome report moves that were not refused but also not played.</para>
        /// <para>When to use: Added to by <see cref="CheckMoves"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: One line for each held move, in the order the moves were checked.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<string> _held = [];

        /// <summary>IDs of units whose too-long move was turned into a first step of a march.</summary>
        /// <remarks>
        /// <para>Purpose: Marks those units, so the defend-post step leaves them out and the outcome can name them.</para>
        /// <para>When to use: Added to by <see cref="CheckMoves"/>, read by <see cref="AfterMoves"/> and <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: The unit IDs as text, compared by ordinal order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly HashSet<string> _converted = new(StringComparer.Ordinal);

        /// <summary>The model's move rows after repeats for a unit are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the last move written for each unit, as the reference does, and tells model moves apart from standing-order moves.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Merge"/>, <see cref="CheckMoves"/> and <see cref="CheckRanged"/>.</para>
        /// <para>Expected outcome: At most one row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _llmMoves = [];

        /// <summary>The model's ranged attack rows after repeats for a unit are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the last attack written for each firing unit, so the merge with the standing orders sees one row for each.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Merge"/>.</para>
        /// <para>Expected outcome: At most one row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _llmRanged = [];

        /// <summary>The model's air strike rows after repeats for a unit are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the last strike written for each aircraft before the strikes are merged with the standing orders.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Merge"/>.</para>
        /// <para>Expected outcome: At most one row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<AirStrikeRow> _llmStrikes = [];

        /// <summary>The model's ferry rows after repeats for a unit are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the last ferry written for each air unit, which is checked later by <see cref="Ferries"/>.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Merge"/> and <see cref="Ferries"/>.</para>
        /// <para>Expected outcome: At most one row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _llmFerries = [];

        /// <summary>The model's air drop rows after repeats for a unit are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the last drop written for each air unit, which is checked later by <see cref="AirDrops"/>.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Merge"/>, <see cref="Ferries"/> and <see cref="AirDrops"/>.</para>
        /// <para>Expected outcome: At most one row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _llmDrops = [];

        /// <summary>The model's embark orders after repeats for a unit are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the last boarding written for each unit, which <see cref="Outcome"/> turns into boarding orders.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: At most one entry for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<OrderEntry.Embark> _llmEmbarks = [];

        /// <summary>The model's missile launches that passed the fire rules and had no repeat.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the launches that become part of the outcome.</para>
        /// <para>When to use: Set by <see cref="Missiles"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: At most one launch for each unit, the last one written.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _llmMissiles = [];

        /// <summary>The moves to check: the standing orders' moves for units the model did not move, then the model's moves.</summary>
        /// <remarks>
        /// <para>Purpose: Lets the model's move for a unit override the move its standing order would make.</para>
        /// <para>When to use: Set by <see cref="Merge"/>, read by <see cref="CheckMoves"/>.</para>
        /// <para>Expected outcome: A list in that order, with possible repeats that <see cref="CheckMoves"/> reports.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _mergedMoves = [];

        /// <summary>The orders the seat's standing orders generated this turn.</summary>
        /// <remarks>
        /// <para>Purpose: Supplies the standing orders' own moves and attacks that are merged with the model's rows.</para>
        /// <para>When to use: Set by <see cref="GenerateStanding"/>, read by <see cref="Merge"/> and <see cref="CheckMoves"/>.</para>
        /// <para>Expected outcome: Empty when the consultation does not take orders.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private OrderSet _standing = OrderSet.Empty;

        /// <summary>The ranged attacks, air strikes and attack picks left after merging the standing orders with the model's rows.</summary>
        /// <remarks>
        /// <para>Purpose: Applies the tempo rule that decides which attacks stand, once, and shares the result with later steps.</para>
        /// <para>When to use: Set by <see cref="Merge"/>, read by <see cref="CheckRanged"/>, <see cref="Ferries"/> and <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: Empty lists until <see cref="Merge"/> runs.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private MergedAttacks _attacks = new([], [], []);

        /// <summary>The moves that passed their checks, including first steps of marches.</summary>
        /// <remarks>
        /// <para>Purpose: Collects the moves that become the outcome's move orders.</para>
        /// <para>When to use: Added to by <see cref="CheckMoves"/> and <see cref="Accept"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: In the order the moves were checked.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<UnitMove> _validMoves = [];

        /// <summary>The moves that passed their checks and came from the model.</summary>
        /// <remarks>
        /// <para>Purpose: Lets <see cref="AfterMoves"/> move the defend posts of units that the model itself moved.</para>
        /// <para>When to use: Added to by <see cref="Accept"/>, read by <see cref="AfterMoves"/>.</para>
        /// <para>Expected outcome: The unit ID as text and the cell it moves to, in the order the moves were checked.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<(string Unit, HexCell To)> _validModelMoves = [];

        /// <summary>The ferry orders that passed the tempo rule.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the ferries that become part of the outcome.</para>
        /// <para>When to use: Set by <see cref="Ferries"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: Empty until <see cref="Ferries"/> runs.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private ImmutableArray<FerryOrder> _ferries = [];

        /// <summary>Starts a pass over one final reply.</summary>
        /// <remarks>
        /// <para>Purpose: Stores the inputs that every step reads.</para>
        /// <para>When to use: Once for each reply, by <see cref="Build"/>.</para>
        /// <para>Expected outcome: A run with empty working lists, ready for <see cref="GenerateStanding"/>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="workspace">The consultation's workspace.</param>
        /// <param name="reply">The final reply as read.</param>
        /// <param name="effects">What applying its rows gave.</param>
        /// <param name="gates">Which parts the consultation may apply.</param>
        public Run(ConsultWorkspace workspace, ParsedReply reply, ReplyRowEffects effects, ReplyGates gates)
        {
            _workspace = workspace;
            _reply = reply;
            _effects = effects;
            _gates = gates;
        }

        /// <summary>The seat that the reply belongs to.</summary>
        /// <remarks>
        /// <para>Purpose: Saves each step from reaching through the workspace for the seat that owns the orders.</para>
        /// <para>When to use: Whenever a step calls a rule that needs the acting seat.</para>
        /// <para>Expected outcome: The workspace's seat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private SeatId Seat => _workspace.Seat;

        /// <summary>Generates the seat's standing orders for the turn and keeps their changes.</summary>
        /// <remarks>
        /// <para>Purpose: The moves and attacks of standing orders are part of the turn's orders, and generating them can change the orders themselves, for example when one is finished.</para>
        /// <para>When to use: First, before the rows of the reply are merged with them.</para>
        /// <para>Expected outcome: The workspace keeps the changed orders and the generated orders are stored for the later steps. Nothing happens when the consultation does not take orders.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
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

        /// <summary>Checks the model's missile launches and keeps the last launch of each unit.</summary>
        /// <remarks>
        /// <para>Purpose: A launch the fire rules refuse, or one for a unit that does not exist, is reported instead of played, and a second launch for the same unit replaces the first.</para>
        /// <para>When to use: Once, before <see cref="Duplicates"/>.</para>
        /// <para>Expected outcome: The launches that passed are stored for the outcome. A reason is added to <paramref name="reasons"/> for each refusal and for each discarded repeat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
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

        /// <summary>Keeps the last row for each unit in every kind of order the reply carries.</summary>
        /// <remarks>
        /// <para>Purpose: The reference plays only the last of two rows that give the same unit the same kind of order, and says so in the reasons.</para>
        /// <para>When to use: Once, after <see cref="Missiles"/> and before <see cref="Merge"/>.</para>
        /// <para>Expected outcome: The move, ranged, strike, ferry, air drop and embark lists hold at most one row for each unit, and a reason is added to <paramref name="reasons"/> for each row discarded.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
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

        /// <summary>Merges the standing orders with the model's moves and attacks.</summary>
        /// <remarks>
        /// <para>Purpose: A model row for a unit overrides that unit's standing order, and the tempo rule then decides which attacks stand, with ferrying and dropping units kept out of the strikes.</para>
        /// <para>When to use: Once, after <see cref="Duplicates"/> and before <see cref="CheckMoves"/>.</para>
        /// <para>Expected outcome: The merged move list and the merged attacks are stored for the later steps.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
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

        /// <summary>Checks each merged move and sorts it into played, held, turned into a march, or refused.</summary>
        /// <remarks>
        /// <para>Purpose: Gives every refusal the reason the reference gives. A unit already on its hex is held, a standing order that is too far is cancelled without a reason, and a long move the model wrote may become the first step of a march.</para>
        /// <para>When to use: Once, after <see cref="Merge"/>.</para>
        /// <para>Expected outcome: Valid moves, held moves and converted units are stored, and a reason is added to <paramref name="reasons"/> for each repeat and refusal. Standing orders whose moves were too far are cancelled in the workspace.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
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

            RefusedLandings.Restore(_workspace, _effects.Landings, _validMoves, _mergedMoves);
        }

        /// <summary>Moves the defend posts of moved units and releases operations whose units moved.</summary>
        /// <remarks>
        /// <para>Purpose: A defend order follows its unit when the model moves it, unless the reply gave the unit a standing order or the move became a march, and operation releases follow the changed orders.</para>
        /// <para>When to use: Once, after <see cref="CheckMoves"/>.</para>
        /// <para>Expected outcome: The workspace holds the moved defend posts and released operations. Nothing happens when the consultation does not take orders.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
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

        /// <summary>Checks the merged ranged attacks and keeps those the rules allow.</summary>
        /// <remarks>
        /// <para>Purpose: Reports a refused attack with its reason, except one that is out of range only because the same reply moves the unit onto the target hex, which the reference drops without a reason.</para>
        /// <para>When to use: Once, after <see cref="AfterMoves"/>.</para>
        /// <para>Expected outcome: The attacks that passed are stored for the outcome, one for each unit, and a reason is added to <paramref name="reasons"/> for each repeat and refusal.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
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

        /// <summary>The ranged attacks that passed their checks.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the attacks that become the outcome's ranged attack orders.</para>
        /// <para>When to use: Set by <see cref="CheckRanged"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: Empty until <see cref="CheckRanged"/> runs.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private ImmutableArray<RangedAttack> _keptRanged = [];

        /// <summary>Builds the model's ferry orders under the tempo rule.</summary>
        /// <remarks>
        /// <para>Purpose: An air unit that strikes or drops this turn cannot also ferry, so the tempo rule drops those ferries and gives the reasons.</para>
        /// <para>When to use: Once, after <see cref="CheckRanged"/>, because it needs the merged strikes.</para>
        /// <para>Expected outcome: The ferries that stand are stored for the outcome, and the reasons for the dropped ones are added to <paramref name="reasons"/>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
        public void Ferries(List<string> reasons)
        {
            ImmutableArray<FerryOrder> model = [.. _llmFerries.Select(row => (Id(row.Unit), row.Cell)).Where(pair => pair.Item1 is not null).Select(pair => new FerryOrder(pair.Item1!.Value, pair.Cell))];
            HashSet<UnitId> striking = [.. _attacks.Strikes.Select(strike => strike.Unit)];
            HashSet<UnitId> dropping = [.. _llmDrops.Select(row => Id(row.Unit)).OfType<UnitId>()];
            (ImmutableArray<FerryOrder> ferries, ImmutableArray<string> dropped) = TempoRuleFerries.Build(_workspace.Map, PlanState.Of(_workspace), Seat, model, striking, dropping, Label);
            _ferries = ferries;
            reasons.AddRange(dropped);
        }

        /// <summary>The air drops that passed the air rules.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the drops that become the outcome's air drop orders.</para>
        /// <para>When to use: Set by <see cref="AirDrops"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: Empty until <see cref="AirDrops"/> runs.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private ImmutableArray<AirDropOrder> _drops = [];

        /// <summary>Checks the model's air drops against the air rules.</summary>
        /// <remarks>
        /// <para>Purpose: A drop for a unit that does not exist, or one the rules refuse, is reported instead of played.</para>
        /// <para>When to use: Once, after the memory and target of the reply are applied and the commander is marked as consulted.</para>
        /// <para>Expected outcome: The drops that passed are stored for the outcome, and a reason is added to <paramref name="reasons"/> for each refusal.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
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

        /// <summary>Gathers everything the steps stored into the outcome of the reply.</summary>
        /// <remarks>
        /// <para>Purpose: Turns the working fields into one value, with the boardings, moves, attacks, ferries, drops and missile launches as an order set, next to the strategy and propaganda text, the reasons, the held moves and the converted units.</para>
        /// <para>When to use: Last, after every other step.</para>
        /// <para>Expected outcome: A <see cref="ReplyOutcome"/>. Rows whose unit or ship ID does not parse are left out of the orders.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">All reasons collected by the steps.</param>
        /// <param name="subscriptions">How many subscriptions the reply stored.</param>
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

        /// <summary>Records a move that passed its checks.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the valid moves in one place, and notes separately the ones the model wrote, because only those move a defend post.</para>
        /// <para>When to use: By <see cref="CheckMoves"/> when a move has no refusal.</para>
        /// <para>Expected outcome: The move is added to the valid moves, and to the model's valid moves when <paramref name="fromModel"/> is true.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="order">The move that passed.</param>
        /// <param name="fromModel">True when the model wrote the move, false when a standing order made it.</param>
        private void Accept(UnitCellRow order, bool fromModel)
        {
            _validMoves.Add(new UnitMove(Id(order.Unit)!.Value, order.Cell));
            if (fromModel)
            {
                _validModelMoves.Add((order.Unit, order.Cell));
            }
        }

        /// <summary>Names a unit for a reason, from its ID.</summary>
        /// <remarks>
        /// <para>Purpose: Reasons name units the way the briefing does, so the model can match them to its own rows.</para>
        /// <para>When to use: When a reason mentions a unit that is held as an ID.</para>
        /// <para>Expected outcome: The label the order checks give for the unit in the seat's view.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="unit">The unit to name.</param>
        private string Label(UnitId unit) => AiOrderChecks.Label(_workspace.View.State, unit.ToString());

        /// <summary>Names a unit for a reason, from the ID text of a row.</summary>
        /// <remarks>
        /// <para>Purpose: Row lists keep unit IDs as the text the model wrote, and this names those without parsing them first.</para>
        /// <para>When to use: When a reason mentions a unit of a row.</para>
        /// <para>Expected outcome: The label the order checks give for the unit in the seat's view.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="unit">The unit ID as text.</param>
        private string Label(string unit) => AiOrderChecks.Label(_workspace.View.State, unit);

        /// <summary>Parses the unit ID text of a row.</summary>
        /// <remarks>
        /// <para>Purpose: Rows carry unit IDs as text, and the order types need real IDs.</para>
        /// <para>When to use: When a row is turned into an order.</para>
        /// <para>Expected outcome: The ID, or null when the text is not a unit ID.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="text">The ID as written.</param>
        private static UnitId? Id(string text) => UnitId.TryParse(text);
    }
}
