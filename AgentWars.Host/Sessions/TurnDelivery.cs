using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;

namespace AgentWars.Host.Sessions;

/// <summary>Sends the drafts of the humans at the start of a resolution.</summary>
/// <remarks>
/// <para>Purpose: Keeps the delivery of drafts out of <see cref="HostedMatch"/>.</para>
/// <para>When to use: By <see cref="HostedMatch.Resolve"/>.</para>
/// <para>Expected outcome: A state with the drafts sent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TurnDelivery
{
    /// <summary>Sends the drafts of the seats that are Ready.</summary>
    /// <remarks>
    /// <para>Purpose: A player's messages go out with their orders, before anything else reads the state. This differs from the reference, which sends them after the resolution. Nothing in the resolution reads messages, so only a message to a side that falls in the same turn differs: here it is delivered.</para>
    /// <para>When to use: At the start of <see cref="HostedMatch.Resolve"/>, with the seats that committed orders.</para>
    /// <para>Expected outcome: Each Ready human's drafts, and those of every knocked-out human, are messages of this turn, in seat order and then in the order of writing. A knocked-out human has nothing to confirm, so its drafts go whether or not its client sent ready, and also when it has dropped. The drafts of an active seat that is not Ready stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state before the resolution.</param>
    /// <param name="ready">The seats whose orders are committed.</param>
    public static MatchState DeliverDrafts(MatchState state, IEnumerable<SeatId> ready)
    {
        IEnumerable<SeatId> fallen = state.Seats.Where(candidate => candidate.Kind == SeatKind.Human && !candidate.IsActive).Select(candidate => candidate.Id);
        foreach (SeatId seat in ready.Union(fallen).OrderBy(candidate => candidate.Number))
        {
            (state, ImmutableArray<SideMessage> sent) = HumanDrafts.Send(state, true, seat);
            if (!sent.IsEmpty)
            {
                GameLog.Debug("Delivered {0} messages of {1}", sent.Length, seat);
            }
        }

        return state;
    }
}
