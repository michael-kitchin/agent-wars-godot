using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Operations;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>Applies what a model's reply says to the consultation's workspace.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyParsedRequestOrders</c> and the parts of reading that change the match. The order of the steps is part of the behavior, because a row can be refused for what an earlier step changed.</para>
/// <para>The steps, in the order they run:</para>
/// <list type="bullet">
/// <item><description>While a reply is read, one method applies standing orders, cargo, queues, hires and dismissals, in the order of the rows. It runs on each reply, so what a first reply applied stays when a repair follows or fails.</description></item>
/// <item><description>Callbacks.</description></item>
/// <item><description>The sides to spare.</description></item>
/// <item><description>Operation commands.</description></item>
/// <item><description>The posture.</description></item>
/// <item><description>The note about refused operations, from all the drop reasons so far.</description></item>
/// <item><description>Standing orders give their moves and attacks.</description></item>
/// <item><description>Missile launches.</description></item>
/// <item><description>Duplicate rows are reported, and the last of each is kept.</description></item>
/// <item><description>Attacks from the model, standing orders and the sweep are merged.</description></item>
/// <item><description>Moves are checked. One that is too long becomes a march.</description></item>
/// <item><description>Standing orders whose move was refused for its distance are cancelled.</description></item>
/// <item><description>Defend posts move with their unit.</description></item>
/// <item><description>Units that the reply took leave their operation.</description></item>
/// <item><description>Ranged attacks are checked, then ferries.</description></item>
/// <item><description>Memory updates.</description></item>
/// <item><description>The campaign target.</description></item>
/// <item><description>The consultation is marked as done, with its strategy and broadcast.</description></item>
/// <item><description>Air drops are checked and refused ones are dropped. Boardings are not checked here: only their duplicates are removed.</description></item>
/// </list>
/// <para>When to use: The consultation applies the rows of each reply as it is read, then applies the rest once, on the final reply.</para>
/// <para>Expected outcome: The workspace holds the changes. Nothing outside it changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplyApplication
{
    /// <summary>Applies the rows that change the match while a reply is read.</summary>
    /// <remarks>
    /// <para>Purpose: Standing orders, cargo, queues, hires and dismissals take effect as the rows are read, in order. A row that the match refuses gives a reason in its place.</para>
    /// <para>When to use: On each reply the consultation reads, before it decides whether to ask for a repair.</para>
    /// <para>Expected outcome: The moves, ranged attacks and embark orders the rows asked for, all the drop reasons so far, and the facts the repair decision needs.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reply">The reply as read.</param>
    /// <param name="context">The facts the reply was read with.</param>
    public static ReplyRowEffects ApplyRows(ConsultWorkspace workspace, ParsedReply reply, ReplyContext context)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(reply);
        ArgumentNullException.ThrowIfNull(context);
        ReplyRowEffects orders = OrderRowApplication.Apply(workspace, reply.Orders, context.Tactical);
        (int produced, ImmutableArray<string> productionReasons) = context.ProductionEnabled ? ProductionApplication.Apply(workspace, reply.Production) : (0, []);
        bool nothingKept = orders.Moves.IsEmpty && orders.RangedAttacks.IsEmpty && orders.Embarks.IsEmpty && reply.AirStrikes.IsEmpty && reply.Ferries.IsEmpty && reply.AirDrops.IsEmpty && reply.Missiles.IsEmpty && orders.AppliedStandingOrderCount == 0;
        return orders with
        {
            DropReasons = [.. orders.DropReasons, .. reply.ProductionDrops, .. productionReasons, .. reply.OtherDrops],
            ProductionAppliedCount = produced,
            EveryActorRowDropped = reply.ExpandedActorRowCount > 0 && nothingKept,
        };
    }

    /// <summary>Applies the callbacks, the sides to spare, the operation commands and the posture of a final reply.</summary>
    /// <remarks>
    /// <para>Purpose: These parts come after the rows were applied and before any move is checked. The reasons of the operations that were refused are also kept as the note the next consultation shows.</para>
    /// <para>When to use: Once, on the final reply of a consultation.</para>
    /// <para>Expected outcome: The reasons so far, and the number of subscriptions stored.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reply">The final reply as read.</param>
    /// <param name="effects">What applying its rows gave.</param>
    /// <param name="gates">Which parts the consultation may apply.</param>
    /// <param name="offered">The rows of the operations table that the prompt offered, or null to list them again from the consultation's view.</param>
    public static ReplyChoices ApplyChoices(ConsultWorkspace workspace, ParsedReply reply, ReplyRowEffects effects, ReplyGates gates, ImmutableArray<OperationCandidate>? offered = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(reply);
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(gates);
        int stored = workspace.Battle is { } battleView && gates.Tactical
            ? ReplyStorage.ApplyBattleCallbacks(workspace, reply.Callbacks, battleView.Battle.SubUnits.Select(unit => unit.Id.ToString()).ToHashSet(StringComparer.Ordinal))
            : ReplyStorage.ApplyCallbacks(workspace, reply.Callbacks);
        ImmutableArray<string>.Builder reasons = ImmutableArray.CreateBuilder<string>();
        reasons.AddRange(effects.DropReasons);
        reasons.AddRange(HoldFireApplication.Apply(workspace, reply.HoldChoice, gates.Tactical));
        if (gates.StrategicChoices)
        {
            if (!reply.Operations.IsDefaultOrEmpty)
            {
                ImmutableArray<OperationCandidate> table = offered ?? Offered(workspace);
                reasons.AddRange(OperationCommandApplication.Apply(workspace, reply.Operations, table, effects.StandingOrderUnits.ToHashSet(StringComparer.Ordinal)).Reasons);
            }

            ReplyChoiceResult posture = PostureChoice.ApplyReply(workspace.State, workspace.Seat, reply.Posture);
            workspace.TryApply(_ => posture.State);
            reasons.AddRange(posture.DropReasons);
            NoteRefusals(workspace, reasons);
        }

        if (!gates.Tactical && !reply.AgreementDecisions.IsDefaultOrEmpty)
        {
            (MatchState decided, ImmutableArray<string> decisionDrops) = AgreementDecisionApplication.Apply(workspace.State, workspace.Seat, reply.AgreementDecisions);
            workspace.TryApply(_ => decided);
            reasons.AddRange(decisionDrops);
        }

        return new ReplyChoices(reasons.ToImmutable(), stored);
    }

    /// <summary>Takes units out of their sea operation when the reply gave them orders of their own.</summary>
    /// <remarks>
    /// <para>Purpose: Runs after the moves are checked and before the ranged attacks are.</para>
    /// <para>When to use: Once, on the final reply, after <see cref="ApplyChoices"/>.</para>
    /// <para>Expected outcome: The number of units released. Nothing happens in a battle or with the orders group off.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="gates">Which parts the consultation may apply.</param>
    public static int ReleaseTakenUnits(ConsultWorkspace workspace, ReplyGates gates)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(gates);
        return gates.StrategicChoices ? OperationRelease.Apply(workspace) : 0;
    }

    /// <summary>Applies the memory updates and the campaign target of a final reply.</summary>
    /// <remarks>
    /// <para>Purpose: Both come after the orders are checked, and before the consultation is marked as done.</para>
    /// <para>When to use: Once, on the final reply.</para>
    /// <para>Expected outcome: The reasons for the updates and the target that were refused, memory first.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reply">The final reply as read.</param>
    /// <param name="gates">Which parts the consultation may apply.</param>
    public static ImmutableArray<string> ApplyMemoryAndTarget(ConsultWorkspace workspace, ParsedReply reply, ReplyGates gates)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(reply);
        ArgumentNullException.ThrowIfNull(gates);
        ImmutableArray<string>.Builder reasons = ImmutableArray.CreateBuilder<string>();
        reasons.AddRange(ReplyStorage.ApplyMemory(workspace, reply.MemoryUpdates, gates.Tactical, gates.MemoryEnabled).Drops);
        if (gates.StrategicChoices && reply.CampaignTarget is { } code)
        {
            ReplyChoiceResult result = CampaignTargetOverride.Apply(workspace.Map, workspace.State, workspace.Seat, code);
            workspace.TryApply(_ => result.State);
            reasons.AddRange(result.DropReasons);
        }

        return reasons.ToImmutable();
    }

    /// <summary>Marks the consultation as done, with its strategy and broadcast.</summary>
    /// <remarks>
    /// <para>Purpose: The last turn it was consulted, the strategy note of the turn and the broadcast are stored.</para>
    /// <para>When to use: Once, on the final reply, after the memory and the campaign target.</para>
    /// <para>Expected outcome: True when the workspace took the marks.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reply">The final reply as read.</param>
    public static bool MarkDone(ConsultWorkspace workspace, ParsedReply reply, ImmutableArray<int> seen = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(reply);
        return ConsultationMarks.Mark(workspace, reply.Strategy, reply.Propaganda, seen);
    }

    /// <summary>Rebuilds the table of operations the prompt would have offered.</summary>
    /// <remarks>
    /// <para>Purpose: An option letter in a reply means a row of the table, so the table is needed when the caller did not keep the one it showed. It includes land options and takes the seat's stored operations as the active ones.</para>
    /// <para>When to use: By <see cref="ApplyRows"/>, when the reply has operation commands and no offered table was passed.</para>
    /// <para>Expected outcome: The candidates in table order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    private static ImmutableArray<OperationCandidate> Offered(ConsultWorkspace workspace) =>
        OperationCandidates.ForSeat(new OperationCandidateRequest
        {
            View = workspace.View,
            Active = workspace.View.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Operations,
            IncludeLand = true,
        });

    /// <summary>Stores the operation refusals of this reply as the seat's operation note.</summary>
    /// <remarks>
    /// <para>Purpose: The next prompt tells the model why its operation commands were dropped, so the refusals that start with <c>operations</c> are kept for the turn.</para>
    /// <para>When to use: By <see cref="ApplyRows"/>, after every strategic reason is gathered.</para>
    /// <para>Expected outcome: The seat's note holds the kept reasons joined by a space with the turn number, or is cleared when none were kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reasons">All the reasons gathered so far.</param>
    private static void NoteRefusals(ConsultWorkspace workspace, ImmutableArray<string>.Builder reasons)
    {
        string[] kept = [.. reasons.Where(reason => reason.StartsWith("operations ", StringComparison.Ordinal))];
        OperationNote? note = kept.Length == 0 ? null : new OperationNote(workspace.View.State.TurnNumber, string.Join(' ', kept));
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { OperationNote = note } }));
    }
}
