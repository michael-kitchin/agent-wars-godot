using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Sends the drafts of the human parties of a battle with the beat that was just played.</summary>
/// <remarks>
/// <para>Purpose: A message that a player writes in a battle goes out with the next beat, as the reference sends a human's staged messages right after it records the beat. It is the beat's twin of <see cref="TurnDelivery"/>.</para>
/// <para>When to use: By <see cref="TurnCycle"/>. Capture it before the beat resolves, because the battle may end with the beat, and deliver after.</para>
/// <para>Expected outcome: Each human party's drafts become messages of the battle and the beat, in seat order and then in the order of writing. A human who is not a party keeps their drafts until the turn resolves.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle and the beat that is about to be played, or null when none is in progress.</param>
/// <param name="Seats">The human seats that are parties of the battle.</param>
internal readonly record struct BeatDelivery((BattleId Id, int Beat)? Battle, ImmutableArray<SeatId> Seats)
{
    /// <summary>Notes the battle, its beat and the human parties before a beat resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The state after the beat may hold no battle, so the numbers are taken first.</para>
    /// <para>When to use: Just before the beat resolves.</para>
    /// <para>Expected outcome: A delivery that sends nothing when no battle is in progress.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state before the beat.</param>
    /// <param name="humanParties">The parties of the battle that a person plays.</param>
    public static BeatDelivery Before(MatchState state, IEnumerable<SeatId> humanParties)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(humanParties);
        return new BeatDelivery(state.Battle is { } battle ? (battle.Id, battle.Beat) : null, [.. humanParties.OrderBy(seat => seat.Number)]);
    }

    /// <summary>Sends the drafts of the noted seats.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="HumanDrafts.Send"/> to each human party, which skips a draft that its sender may no longer send and keeps those of a seat that a stand-in plays.</para>
    /// <para>When to use: Right after the beat resolves.</para>
    /// <para>Expected outcome: The state with the drafts sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state after the beat.</param>
    public MatchState Deliver(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (Battle is null)
        {
            return state;
        }

        foreach (SeatId seat in Seats)
        {
            (state, ImmutableArray<SideMessage> sent) = HumanDrafts.Send(state, true, seat, Battle);
            if (!sent.IsEmpty)
            {
                GameLog.Debug("Delivered {0} messages of {1} with a beat", sent.Length, seat);
            }
        }

        return state;
    }
}
