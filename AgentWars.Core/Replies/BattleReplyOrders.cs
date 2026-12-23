using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Turns the rows of a final reply to a battle consultation into the orders of one beat.</summary>
/// <remarks>
/// <para>Purpose: Ports the battle branch of <c>applyParsedRequestOrders</c>: the moves that the march rules clamp to a first leg or hold on a firing cell, the ranged attacks and air strikes that pass the battle's own checks, the ferries and boardings, the air drops, and the automatic fire of units no row claimed. A reply in a battle writes no operation, campaign target, posture, standing order or agreement decision.</para>
/// <para>When to use: Once for each final reply of a consultation that the workspace's battle view belongs to, after the rows and choices were applied.</para>
/// <para>Expected outcome: A <see cref="ReplyOutcome"/> whose <see cref="ReplyOutcome.BattleOrders"/> holds the beat's orders and whose drop reasons are in the order they arose.</para>
/// <para>Exceptions: An invalid operation exception when the workspace holds no battle.</para>
/// </remarks>
internal static class BattleReplyOrders
{
    /// <summary>Builds the outcome of a final reply in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the reference's steps in its order, because a reason can depend on an earlier step and the reasons are listed in the order they arose.</para>
    /// <para>When to use: By <see cref="ReplyOrders.Build"/> when the gates say a battle.</para>
    /// <para>Expected outcome: The orders that passed and the reasons for the rest. The seat's last consultation turn, beat entry and seen messages are marked in the workspace.</para>
    /// <para>Exceptions: An invalid operation exception when the workspace holds no battle.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reply">The final reply as read.</param>
    /// <param name="effects">What applying its rows gave.</param>
    /// <param name="choices">What applying its choices gave.</param>
    /// <param name="gates">Which parts the consultation may apply.</param>
    public static ReplyOutcome Build(ConsultWorkspace workspace, ParsedReply reply, ReplyRowEffects effects, ReplyChoices choices, ReplyGates gates)
    {
        BattleView view = workspace.Battle ?? throw new InvalidOperationException("The workspace holds no battle.");
        GameLog.Debug("Building the orders of a battle reply of {0} in beat {1}", workspace.Seat, view.Battle.Beat);
        var run = new Run(workspace, view, reply, effects);
        List<string> reasons = [.. choices.DropReasons];
        run.Duplicates(reasons);
        run.Moves(reasons);
        run.Attacks(reasons);
        run.Support(reasons);
        reasons.AddRange(ReplyApplication.ApplyMemoryAndTarget(workspace, reply, gates));
        ConsultationMarks.MarkBattle(workspace, reply.Strategy, reply.Propaganda, gates.SeenMessageIds);
        run.Drops(reasons);
        return run.Outcome(reasons, choices.StoredSubscriptions);
    }

    /// <summary>Holds the state of one pass over a battle reply while its steps run in order.</summary>
    /// <remarks>
    /// <para>Purpose: The steps pass their results to each other, such as the moves that passed their checks, so this class keeps them in fields instead of long argument lists.</para>
    /// <para>When to use: <see cref="Build"/> makes one for each reply.</para>
    /// <para>Expected outcome: After the last step, <see cref="Outcome"/> turns the fields into a <see cref="ReplyOutcome"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Run
    {
        /// <summary>The consultation's workspace.</summary>
        /// <remarks>
        /// <para>Purpose: Gives the steps the state, which holds the seat's list of spared sides.</para>
        /// <para>When to use: Read by the steps that sweep for automatic fire.</para>
        /// <para>Expected outcome: Set once by the constructor.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ConsultWorkspace _workspace;

        /// <summary>The battle as the seat sees it.</summary>
        /// <remarks>
        /// <para>Purpose: Supplies the context, the march cache and the seat's owner.</para>
        /// <para>When to use: Read by every step.</para>
        /// <para>Expected outcome: Set once by the constructor.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly BattleView _view;

        /// <summary>The final reply as read.</summary>
        /// <remarks>
        /// <para>Purpose: Supplies the strike, ferry, drop rows and the exit flag.</para>
        /// <para>When to use: Read by the steps that take those rows.</para>
        /// <para>Expected outcome: Set once by the constructor.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ParsedReply _reply;

        /// <summary>What applying the rows of the reply gave.</summary>
        /// <remarks>
        /// <para>Purpose: Supplies the moves, ranged attacks and boardings that the row step collected.</para>
        /// <para>When to use: Read by <see cref="Duplicates"/>.</para>
        /// <para>Expected outcome: Set once by the constructor.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ReplyRowEffects _effects;

        /// <summary>The moves of the reply after repeats for a unit are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: The last row for a unit wins.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Moves"/>.</para>
        /// <para>Expected outcome: One row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _moves = [];

        /// <summary>The ranged rows of the reply after repeats are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: The last row for a unit wins.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Attacks"/>.</para>
        /// <para>Expected outcome: One row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _ranged = [];

        /// <summary>The air strike rows of the reply after repeats are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: The last row for a unit wins.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Attacks"/>.</para>
        /// <para>Expected outcome: One row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<AirStrikeRow> _strikes = [];

        /// <summary>The ferry rows of the reply after repeats are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: The last row for a unit wins.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Attacks"/> and <see cref="Support"/>.</para>
        /// <para>Expected outcome: One row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _ferries = [];

        /// <summary>The air drop rows of the reply after repeats are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: The last row for a unit wins.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Attacks"/> and <see cref="Drops"/>.</para>
        /// <para>Expected outcome: One row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<UnitCellRow> _drops = [];

        /// <summary>The boarding rows of the reply after repeats are dropped.</summary>
        /// <remarks>
        /// <para>Purpose: The last row for a unit wins.</para>
        /// <para>When to use: Set by <see cref="Duplicates"/>, read by <see cref="Support"/>.</para>
        /// <para>Expected outcome: One row for each unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<OrderEntry.Embark> _embarks = [];

        /// <summary>Descriptions of moves that were held because the unit is already on the cell.</summary>
        /// <remarks>
        /// <para>Purpose: Lets the outcome report moves that were not refused but also not played.</para>
        /// <para>When to use: Added to by <see cref="Moves"/>, read by <see cref="Outcome"/>.</para>
        /// <para>Expected outcome: One line for each held move, in the order the moves were checked.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<string> _held = [];

        /// <summary>The moves that passed their checks, clamped to this beat's first leg.</summary>
        /// <remarks>
        /// <para>Purpose: The beat plays these, and the later checks project the battle after them.</para>
        /// <para>When to use: Added to by <see cref="Moves"/>.</para>
        /// <para>Expected outcome: One move for each unit that goes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<BeatMove> _validMoves = [];

        /// <summary>The ranged attacks that passed their checks.</summary>
        /// <remarks>
        /// <para>Purpose: The beat plays these.</para>
        /// <para>When to use: Added to by <see cref="Attacks"/>.</para>
        /// <para>Expected outcome: The model's attacks first, then the sweep's.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<BeatFire> _validRanged = [];

        /// <summary>The air strikes that passed their checks.</summary>
        /// <remarks>
        /// <para>Purpose: The beat plays these.</para>
        /// <para>When to use: Added to by <see cref="Attacks"/>.</para>
        /// <para>Expected outcome: The model's strikes first, then the sweep's.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<BeatStrike> _validStrikes = [];

        /// <summary>The ferries that passed their checks.</summary>
        /// <remarks>
        /// <para>Purpose: The beat plays these.</para>
        /// <para>When to use: Added to by <see cref="Support"/>.</para>
        /// <para>Expected outcome: One ferry for each unit that goes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<BeatFerry> _validFerries = [];

        /// <summary>The boardings that passed their checks.</summary>
        /// <remarks>
        /// <para>Purpose: The beat plays these.</para>
        /// <para>When to use: Added to by <see cref="Support"/>.</para>
        /// <para>Expected outcome: One boarding for each unit that boards.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<BeatEmbark> _validEmbarks = [];

        /// <summary>The air drops that passed their checks.</summary>
        /// <remarks>
        /// <para>Purpose: The beat plays these.</para>
        /// <para>When to use: Added to by <see cref="Drops"/>.</para>
        /// <para>Expected outcome: One drop for each unit that drops.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly List<BeatDrop> _validDrops = [];

        /// <summary>The battle after the moves that passed, as the plan state shows it.</summary>
        /// <remarks>
        /// <para>Purpose: Strikes and ferries are checked against the units where they will stand.</para>
        /// <para>When to use: Set by <see cref="Moves"/>, read by <see cref="Attacks"/> and <see cref="Support"/>.</para>
        /// <para>Expected outcome: The battle itself when no move passed.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private BattleContext _planned;

        /// <summary>The battle after the marches of the moves that passed, with the cargo carried along.</summary>
        /// <remarks>
        /// <para>Purpose: Ferries and boardings are checked against the projected battle.</para>
        /// <para>When to use: Set by <see cref="Moves"/>, read by <see cref="Support"/>.</para>
        /// <para>Expected outcome: The battle itself when no move passed.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private BattleContext _projected;

        /// <summary>Starts a pass over one reply.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps what the steps share.</para>
        /// <para>When to use: Once for each reply, by <see cref="Build"/>.</para>
        /// <para>Expected outcome: A run whose contexts are the battle as it stands.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="workspace">The consultation's workspace.</param>
        /// <param name="view">The battle view.</param>
        /// <param name="reply">The final reply.</param>
        /// <param name="effects">What applying the rows gave.</param>
        public Run(ConsultWorkspace workspace, BattleView view, ParsedReply reply, ReplyRowEffects effects)
        {
            _workspace = workspace;
            _view = view;
            _reply = reply;
            _effects = effects;
            _planned = view.Context;
            _projected = view.Context;
        }

        /// <summary>The seat's owner in the battle.</summary>
        /// <remarks>
        /// <para>Purpose: Every check compares unit owners with it.</para>
        /// <para>When to use: Read by the steps.</para>
        /// <para>Expected outcome: The owner of the consulted seat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private Owner Side => _view.Own;

        /// <summary>Drops the earlier rows of a unit that has several, and says so.</summary>
        /// <remarks>
        /// <para>Purpose: The last row for a unit wins, and each discarded row is a reason, kind by kind in the reference's order.</para>
        /// <para>When to use: First, after the choices were applied.</para>
        /// <para>Expected outcome: One row for each unit in every list, and a reason for each unit that had more.</para>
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
            _moves = ReplyDuplicates.KeepLast(moves, row => row.Unit);
            _ranged = ReplyDuplicates.KeepLast(ranged, row => row.Unit);
            _strikes = ReplyDuplicates.KeepLast(strikes, row => row.Unit);
            _ferries = ReplyDuplicates.KeepLast(ferries, row => row.Unit);
            _drops = ReplyDuplicates.KeepLast(drops, row => row.Unit);
            _embarks = ReplyDuplicates.KeepLast(embarks, row => row.Unit);
        }

        /// <summary>Checks each move against the march rules and clamps it to this beat's first leg.</summary>
        /// <remarks>
        /// <para>Purpose: Ports the tactical branch of the movement loop: a unit already on its cell is held, a refused march is a reason, a march that makes no progress is a reason, and a clamped march is kept unless it would pull a shooter off its firing cell.</para>
        /// <para>When to use: After <see cref="Duplicates"/>.</para>
        /// <para>Expected outcome: The valid moves, the held lines and the battle after the moves.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
        public void Moves(List<string> reasons)
        {
            HashSet<string> seen = new(StringComparer.Ordinal);
            IReadOnlySet<SeatId> spared = StandingOrderActions.SparedBy(_workspace.State, Side);
            foreach (UnitCellRow order in _moves)
            {
                string label = Label(order.Unit);
                if (!seen.Add(order.Unit))
                {
                    reasons.Add($"Duplicate order for {label}");
                    continue;
                }

                SubUnit? at = _view.Find(order.Unit);
                if (at is not null && at.Cell == order.Cell)
                {
                    _held.Add($"{label} -> {order.Cell}: {AiOrderChecks.AlreadyArrived}");
                    continue;
                }

                SubUnitId? id = SubUnitId.TryParse(order.Unit);
                MovementOutcome outcome = id is { } known
                    ? MovementOutcomes.ForSide(_view.Context, _view.Cache, Side, new BeatMove(known, order.Cell))
                    : new MovementOutcome(MovementBlock.UnknownUnit, order.Cell);
                if (!outcome.Ok)
                {
                    string suffix = outcome.Block == MovementBlock.OutOfRange && !string.IsNullOrEmpty(outcome.PlannerReason) ? $" ({outcome.PlannerReason})" : string.Empty;
                    reasons.Add($"Tactical march {label} -> {order.Cell}: {outcome.Code(false)}{suffix}");
                    continue;
                }

                if (id is not { } march)
                {
                    continue;
                }

                if (at is not null && outcome.Applied == at.Cell)
                {
                    if (order.Cell != at.Cell)
                    {
                        reasons.Add($"Tactical march {label} -> {order.Cell}: out_of_range (no_progress)");
                    }

                    continue;
                }

                if (outcome.Applied != order.Cell)
                {
                    if (ClampedMoveGuards.HoldsShooter(_view.Context, march, (order.Cell, outcome.Applied), spared))
                    {
                        reasons.Add($"Tactical march {label}: held on its firing cell");
                        continue;
                    }

                    reasons.Add($"Tactical march {label}: clamped explicit_move destination to first leg this beat ({order.Cell} → {outcome.Applied})");
                }

                _validMoves.Add(new BeatMove(march, outcome.Applied));
            }

            if (_validMoves.Count > 0)
            {
                _planned = _view.Context with { Battle = PlanStateMovement.Apply(_workspace.State, _view.Battle, _validMoves) };
                _projected = _view.Context with { Battle = BattleProjection.AfterMarches(_view.Context, _view.Cache, Side, _validMoves) };
            }
        }

        /// <summary>Checks the ranged attacks and air strikes, with the sweep's automatic fire added for units no row claimed.</summary>
        /// <remarks>
        /// <para>Purpose: Ports <c>mergeCommanderAttackOrders</c> for a battle and the checks of its rows. The model's rows win, a unit that ferries or drops is not swept, and a side on the spared list is not swept at.</para>
        /// <para>When to use: After <see cref="Moves"/>.</para>
        /// <para>Expected outcome: The valid ranged attacks and air strikes, the model's first.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
        public void Attacks(List<string> reasons)
        {
            HashSet<SubUnitId> claimed = [.. _ranged.Select(row => SubUnitId.TryParse(row.Unit)).Concat(_strikes.Select(row => SubUnitId.TryParse(row.Unit))).Concat(_ferries.Select(row => SubUnitId.TryParse(row.Unit))).Concat(_drops.Select(row => SubUnitId.TryParse(row.Unit))).OfType<SubUnitId>()];
            TempoAttacks sweep = RangedTargets.Tempo(new TempoAttackArgs
            {
                Battle = _view.Context,
                Player = Side,
                AlreadyAttacking = claimed,
                HoldFireParents = TempoRuleAttacks.HoldingFire(_workspace.State, Side),
                SparedSides = StandingOrderActions.SparedBy(_workspace.State, Side),
            });
            HashSet<string> seenRanged = new(StringComparer.Ordinal);
            foreach (UnitCellRow row in _ranged.Concat(sweep.Ranged.Select(fire => new UnitCellRow(fire.Unit.ToString(), fire.Target))))
            {
                if (!seenRanged.Add(row.Unit))
                {
                    reasons.Add($"Duplicate ranged for {Label(row.Unit)}");
                    continue;
                }

                SubUnitId? parsed = SubUnitId.TryParse(row.Unit);
                string? refusal = parsed is { } id ? RangedTargetValidation.Validate(_view.Context, [id], row.Cell, Side).Reason : $"{row.Unit}: Unit not in tactical battle.";
                if (refusal is null && parsed is { } accepted)
                {
                    _validRanged.Add(new BeatFire(accepted, row.Cell));
                }
                else
                {
                    reasons.Add($"Ranged {Label(row.Unit)} -> {row.Cell}: {refusal}");
                }
            }

            HashSet<string> seenStrikes = new(StringComparer.Ordinal);
            foreach (AirStrikeRow row in _strikes.Concat(sweep.AirStrikes.Select(strike => new AirStrikeRow(strike.Unit.ToString(), strike.Target, strike.TargetType))))
            {
                if (!seenStrikes.Add(row.Unit))
                {
                    reasons.Add($"Duplicate air strike for {Label(row.Unit)}");
                    continue;
                }

                if (OwnUnit(row.Unit) is not { } own)
                {
                    reasons.Add($"Air strike {Label(row.Unit)}: {NotOwnReason}");
                    continue;
                }

                SubUnitId id = own.Id;
                BattleCheck check = StrikeChecks.ValidateForAi(_planned, new BeatStrike(id, row.Cell, row.TargetType));
                if (check.IsValid)
                {
                    _validStrikes.Add(new BeatStrike(id, row.Cell, row.TargetType));
                }
                else
                {
                    reasons.Add($"Air strike {Label(row.Unit)}: {check.Reason}");
                }
            }
        }

        /// <summary>Checks the ferries and the boardings.</summary>
        /// <remarks>
        /// <para>Purpose: Ports the tactical ferry and embark loops: an air unit that strikes does not ferry, a row for another commander's unit is refused, and the checks read the battle after the moves.</para>
        /// <para>When to use: After <see cref="Attacks"/>.</para>
        /// <para>Expected outcome: The valid ferries and boardings.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
        public void Support(List<string> reasons)
        {
            HashSet<string> striking = [.. _validStrikes.Select(strike => strike.Unit.ToString())];
            foreach (UnitCellRow row in _ferries)
            {
                string label = Label(row.Unit);
                if (striking.Contains(row.Unit))
                {
                    reasons.Add($"Air unit {label} cannot strike and ferry in the same tactical turn");
                    continue;
                }

                if (OwnUnit(row.Unit) is not { } own)
                {
                    reasons.Add($"Ferry {label}: {NotOwnReason}");
                    continue;
                }

                SubUnitId id = own.Id;
                string? refusal = FerryRefusal(id, row.Cell);
                if (refusal is null)
                {
                    _validFerries.Add(new BeatFerry(id, row.Cell));
                }
                else
                {
                    reasons.Add($"Ferry {label}: {refusal}");
                }
            }

            foreach (OrderEntry.Embark row in _embarks)
            {
                if (OwnUnit(row.Unit) is not { } own)
                {
                    reasons.Add($"Embark {Label(row.Unit)}: {NotOwnReason}");
                    continue;
                }

                SubUnitId land = own.Id;
                SubUnitId? carrier = SubUnitId.TryParse(row.Ship);
                string? refusal = carrier is { } ship
                    ? EmbarkChecks.Validate(_projected, Side, new BeatEmbark(land, ship)).Reason
                    : $"Embark units not found on tactical snapshot ({BattleLabels.Of(land)} / {row.Ship})";
                if (refusal is null && carrier is { } boarded)
                {
                    _validEmbarks.Add(new BeatEmbark(land, boarded));
                }
                else
                {
                    reasons.Add($"Embark {Label(row.Unit)}: {refusal}");
                }
            }
        }

        /// <summary>Checks the air drops.</summary>
        /// <remarks>
        /// <para>Purpose: Ports <c>tacticalAirDropRefusal</c>: the drop is checked against the battle as it stands, after the memory and marks steps.</para>
        /// <para>When to use: Last.</para>
        /// <para>Expected outcome: The valid air drops.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">The list the reasons are appended to.</param>
        public void Drops(List<string> reasons)
        {
            foreach (UnitCellRow row in _drops)
            {
                SubUnitId? id = SubUnitId.TryParse(row.Unit);
                string? refusal = id is { } known ? BattleAirDrops.Refusal(_view.Context, known, row.Cell) : "Unknown unit";
                if (refusal is null && id is { } dropped)
                {
                    _validDrops.Add(new BeatDrop(dropped, row.Cell));
                }
                else
                {
                    reasons.Add($"Air drop {Label(row.Unit)}: {refusal}");
                }
            }
        }

        /// <summary>Gathers the result.</summary>
        /// <remarks>
        /// <para>Purpose: Turns the fields into the immutable outcome.</para>
        /// <para>When to use: After the last step.</para>
        /// <para>Expected outcome: An outcome with an empty strategic order set and the beat's orders.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reasons">Every reason a part of the reply was left out.</param>
        /// <param name="stored">The subscriptions the reply stored.</param>
        public ReplyOutcome Outcome(List<string> reasons, int stored) =>
            new()
            {
                Orders = OrderSet.Empty,
                Strategy = _reply.Strategy,
                Propaganda = _reply.Propaganda,
                DropReasons = [.. reasons],
                HeldReasons = [.. _held],
                ConvertedToMarch = [],
                AttackPicks = [],
                StoredSubscriptions = stored,
                BattleOrders = new BeatOrders([.. _validMoves], [.. _validRanged], [.. _validStrikes], [.. _validDrops], [.. _validFerries], [.. _validEmbarks], _reply.ExitBattle && !BattleExitRule.MustStay(_view.Context.State, _view.Battle, _view.Own)),
            };

        /// <summary>Names a unit for a reason, from the ID text of a row.</summary>
        /// <remarks>
        /// <para>Purpose: Row lists keep unit IDs as the text the model wrote.</para>
        /// <para>When to use: When a reason mentions a unit of a row.</para>
        /// <para>Expected outcome: The battle's label for a sub-unit that fights, otherwise the text as written.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="unit">The ID as written.</param>
        private string Label(string unit) => SubUnitId.TryParse(unit) is { } id && _view.Find(unit) is not null ? BattleLabels.Of(id) : unit;

        /// <summary>The reason a row for another commander's unit is refused.</summary>
        /// <remarks>
        /// <para>Purpose: Ports the text of <c>dropReasonWhenTacticalUnitIsNotSeat</c>.</para>
        /// <para>When to use: After <see cref="OwnUnit"/> found no unit of the seat.</para>
        /// <para>Expected outcome: The same text for every kind of row.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private const string NotOwnReason = "unit belongs to another commander";

        /// <summary>Finds the sub-unit that a row names when it belongs to the consulted seat.</summary>
        /// <remarks>
        /// <para>Purpose: Ports <c>dropReasonWhenTacticalUnitIsNotSeat</c>: the air, ferry and boarding checks accept any computer-led unit, so another commander's row has to be refused first.</para>
        /// <para>When to use: Before the strike, ferry and boarding checks.</para>
        /// <para>Expected outcome: The sub-unit, or null when it is not in the battle or is another commander's.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="unit">The ID as written.</param>
        private SubUnit? OwnUnit(string unit) => _view.Find(unit) is { } found && found.Owner == Side ? found : null;

        /// <summary>Says why a ferry is refused.</summary>
        /// <remarks>
        /// <para>Purpose: Ports <c>validateTacticalOpponentFerryOrder</c>, which reads the unit from the plan state and the airports from the projected battle.</para>
        /// <para>When to use: For each ferry row of the seat's own units.</para>
        /// <para>Expected outcome: Null when the ferry may go, otherwise the reason.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="unit">The ferrying unit.</param>
        /// <param name="destination">Where it goes.</param>
        private string? FerryRefusal(SubUnitId unit, HexCell destination)
        {
            if (_planned.Find(unit) is not { } air)
            {
                return $"Unit not found: {BattleLabels.Of(unit)}";
            }

            if (_workspace.State.IsHuman(air.Owner) || air.Owner == Owner.Neutral)
            {
                return "Only opponent units can ferry in tactical AI flow";
            }

            if (air.Type != UnitType.Air)
            {
                return "Only air units can ferry";
            }

            return !_view.Context.Cells.Contains(destination) ? "Destination not on tactical map" : FerryAirportRules.RejectionReason(_projected.Battle, air.Cell, destination, air.Owner);
        }
    }
}
