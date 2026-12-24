using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>What a final reply came to: the orders and everything the next consultation and the log say about them.</summary>
/// <remarks>
/// <para>Purpose: Ports the success result of <c>applyParsedRequestOrders</c>. It never changes.</para>
/// <para>When to use: Returned by <see cref="ReplyOrders.Build"/>.</para>
/// <para>Expected outcome: The orders that passed, in the order the host plays them, and the reasons for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplyOutcome
{
    /// <summary>The strategic orders of the reply that passed their checks.</summary>
    /// <remarks>
    /// <para>Purpose: Is what the host plays for the seat when the consultation finishes.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/>; read by <see cref="AgentWars.Core.Commanders.ModelCommander"/>, which submits them, and by <see cref="AgentWars.Core.Consultations.Consultation"/> and <see cref="AgentWars.Core.Consultations.ConsultSummaryLine"/> for the log.</para>
    /// <para>Expected outcome: In the order the host plays them; empty for a battle reply, whose rows are in <see cref="BattleOrders"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OrderSet Orders { get; init; }

    /// <summary>The strategy text that the model wrote in its reply.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the commander's stated plan beside its orders, so that a battle plan can carry it.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/> from the parsed reply; read by <see cref="AgentWars.Core.Commanders.ModelCommander"/> for a battle plan.</para>
    /// <para>Expected outcome: The model's own text; an empty string when the reply gave none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Strategy { get; init; }

    /// <summary>The broadcast that the model wrote in its reply.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the public message of the reply with the outcome that it came with.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/> from the parsed reply; read by tests.</para>
    /// <para>Expected outcome: The model's own text; an empty string when the reply gave none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Propaganda { get; init; }

    /// <summary>Every reason that a part of the reply was refused, in the order the checks ran.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the next consultation and the log what was left out and why.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/> from the order, production and other checks; read by <see cref="AgentWars.Core.Consultations.Consultation"/>, which logs their counts, and by <see cref="AgentWars.Core.Consultations.ConsultSummaryLine"/>.</para>
    /// <para>Expected outcome: One line for each refusal; empty when every part passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> DropReasons { get; init; }

    /// <summary>The moves that were left out because the unit already stood where it was sent.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps these apart from the refusals, since the unit simply stays.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/>; read by <see cref="AgentWars.Core.Consultations.Consultation"/> and <see cref="AgentWars.Core.Consultations.ConsultSummaryLine"/> for their counts.</para>
    /// <para>Expected outcome: One line for each such move; empty when no move was redundant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> HeldReasons { get; init; }

    /// <summary>The units whose move reached beyond one turn and was turned into a march order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the log say how many moves became marches.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/>; read by <see cref="AgentWars.Core.Consultations.Consultation"/> and <see cref="AgentWars.Core.Consultations.ConsultSummaryLine"/> for their counts.</para>
    /// <para>Expected outcome: Unit ids in the order the moves were checked; empty when no move was converted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> ConvertedToMarch { get; init; }

    /// <summary>The attacks that the engine chose for the seat while checking the reply.</summary>
    /// <remarks>
    /// <para>Purpose: Kept so the planned attacks can be stored with the seat's memory when the plan is stored.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/>; read by <see cref="ReplyOrders.StoreConsultedPlan"/>.</para>
    /// <para>Expected outcome: The picks in the order they were made; empty when the engine chose none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<PlannedAttack> AttackPicks { get; init; }

    /// <summary>The number of event subscriptions that the reply stored.</summary>
    /// <remarks>
    /// <para>Purpose: Reports with the outcome the count that the consultation adds to the uses of the events group.</para>
    /// <para>When to use: Set by <see cref="ReplyOrderRun.Outcome"/> from <see cref="ReplyChoices.StoredSubscriptions"/>; read by tests.</para>
    /// <para>Expected outcome: A count from 0; 0 when the reply stored none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int StoredSubscriptions { get; init; }

    /// <summary>The orders of the beat, when the reply belongs to a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's rows name sub-units and tactical cells, which the strategic order set cannot hold.</para>
    /// <para>When to use: Read for a battle consultation, where <see cref="Orders"/> is empty.</para>
    /// <para>Expected outcome: Null for a strategic reply. For a battle, the rows that passed their checks, with the exit flag the reply asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatOrders? BattleOrders { get; init; }
}
