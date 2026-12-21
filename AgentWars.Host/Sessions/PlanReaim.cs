using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>Aims a plan that a seat kept through a battle again when a battle answer changed its spared sides.</summary>
/// <remarks>
/// <para>Purpose: The reference picks new targets for the automatic attacks of a stored plan when the list of spared sides changes (<c>repickStoredPlanAttacks</c>). A plan now waits through a battle, so this can happen.</para>
/// <para>When to use: By the turn cycle, after a battle answer was taken, with the list from before it.</para>
/// <para>Expected outcome: The seat's kept plan and its attack picks are replaced only when an attack of the plan was aimed at a side that is spared now. Nothing changes otherwise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlanReaim
{
    /// <summary>Reads the sides that a seat spares.</summary>
    /// <remarks>
    /// <para>Purpose: The list before a battle answer.</para>
    /// <para>When to use: Before the answer is taken.</para>
    /// <para>Expected outcome: The seat's spared sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    /// <param name="seat">The seat.</param>
    public static ImmutableArray<SparedSide> SparedOf(HostedMatch match, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(match);
        ImmutableArray<SparedSide> spared = match.State.Seats.FirstOrDefault(row => row.Id == seat)?.Memory.SparedSides ?? [];
        return spared.IsDefault ? [] : spared;
    }

    /// <summary>Aims the seat's kept plan again when its spared sides changed.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: After a battle answer.</para>
    /// <para>Expected outcome: See the type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    /// <param name="commitments">The commitments of the turn.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="before">The spared sides before the answer.</param>
    public static void Apply(HostedMatch match, TurnCommitments commitments, SeatId seat, ImmutableArray<SparedSide> before)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(commitments);
        if (!commitments.HasCommitted(seat) || SparedOf(match, seat).SequenceEqual(before))
        {
            return;
        }

        bool led = match.IsLed(seat);
        OrderSet? plan = led ? match.ModelOrdersOf(seat) : commitments.Orders[seat];
        if (plan is null)
        {
            return;
        }

        ImmutableArray<PlannedAttack> picks = match.State.Seats.First(row => row.Id == seat).Memory.PlannedAttacks;
        (OrderSet next, ImmutableArray<PlannedAttack> nextPicks) = StoredPlanAttacks.Repick(match.Map, match.State, seat, plan, picks);
        if (ReferenceEquals(next, plan))
        {
            return;
        }

        GameLog.Debug("Aimed the kept plan of {0} again after its spared sides changed", seat);
        match.Adopt(match.State.WithSeat(seat, row => row with { Memory = row.Memory with { PlannedAttacks = nextPicks } }));
        if (led)
        {
            match.RestoreModelOrders(seat, next);
        }
        else
        {
            commitments.Commit(seat, next);
        }
    }
}
