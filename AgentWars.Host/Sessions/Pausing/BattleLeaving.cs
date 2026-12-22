using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions.Pausing;

/// <summary>Takes absent seats out of a battle that waits for them.</summary>
/// <remarks>
/// <para>Purpose: A battle whose human parties have all dropped waits for them, and with other people waiting too it must be possible to end it. A party's plan for the beat has to go first, because with a plan in place an exit only marks the wish to leave and waits for a beat that a paused battle never plays.</para>
/// <para>When to use: When the person in control answers standing orders for such a seat, and when a seat of the battle was released or removed.</para>
/// <para>Expected outcome: The battle ends as it does when its party exits, and the turn goes on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleLeaving
{
    /// <summary>Has the absent seats leave the open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Takes back each absent seat's plan, then calls Exit once.</para>
    /// <para>When to use: Only while every human party of the battle is absent.</para>
    /// <para>Expected outcome: True when the battle ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    /// <param name="keeper">The keeper, whose stored state ends the battle too while the AI sides plan.</param>
    /// <param name="absent">The human parties of the battle, all of them absent.</param>
    public static bool Leave(HostedMatch match, Saving.SessionKeeper keeper, ImmutableArray<SeatId> absent)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(keeper);
        if (absent.IsDefaultOrEmpty)
        {
            return false;
        }

        foreach (SeatId seat in absent)
        {
            match.Battles.TakeBackBeat(seat);
        }

        AgentWars.Core.Battles.Battle? left = match.State.Battle;
        Battles.BeatStep step = match.Battles.Exit(absent[0]);
        if (left is not null && step.Ended)
        {
            keeper.BattleLeft(Battles.BattleEndings.ModeOf(left));
        }

        return step.Refusal is null;
    }
}
