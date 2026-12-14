using System.Collections.Immutable;
using AgentWars.Core.Consultations;

namespace AgentWars.Core.Replies;

/// <summary>Applies what a model's reply says to the consultation's workspace.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyParsedRequestOrders</c> and the parts of reading that change the match. The order of the steps is part of the behavior, because a row can be refused for what an earlier step changed.</para>
/// <para>The steps, in order:</para>
/// <list type="number">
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
}
