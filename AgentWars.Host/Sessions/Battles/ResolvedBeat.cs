using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>The beat that resolved last, with what it did and how it left the battle.</summary>
/// <remarks>
/// <para>Purpose: The broadcast sends the playback after the beat, and with the end of the battle the playback, the reason and the winner of a battle that ended by itself.</para>
/// <para>When to use: Kept in <see cref="BattleRunner.LastBeat"/> after each resolved beat.</para>
/// <para>Expected outcome: Not saved and not sent as it is. It is empty right after a match was loaded.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle that the beat belongs to.</param>
/// <param name="Beat">The beat that was planned and has now resolved, which is the beat number of the battle before it.</param>
/// <param name="Playback">What the beat did.</param>
/// <param name="EndReason">Why the beat ended the battle, or null when it did not.</param>
/// <param name="Winner">The only side with sub-units left after an elimination, or null.</param>
internal sealed record ResolvedBeat(BattleId Battle, int Beat, BeatPlayback Playback, BattleEndReason? EndReason, Owner? Winner)
{
    /// <summary>Builds the record of a beat from the battle before and after it.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the reason from the battle after the beat, and the winner from the sub-units that are left.</para>
    /// <para>When to use: When a beat resolved.</para>
    /// <para>Expected outcome: A winner only for an elimination with one owner left. A limit, quiet, exit, idle or mutual end gives none.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when a battle or the playback is null.</para>
    /// </remarks>
    /// <param name="before">The battle as it was planned.</param>
    /// <param name="after">The battle after the beat.</param>
    /// <param name="playback">What the beat did.</param>
    public static ResolvedBeat Of(Battle before, Battle after, BeatPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(playback);
        Owner? winner = null;
        if (after.EndReason == BattleEndReason.Elimination)
        {
            Owner[] left = [.. after.SubUnits.Select(unit => unit.Owner).Distinct()];
            if (left.Length == 1)
            {
                winner = left[0];
            }
        }

        return new ResolvedBeat(before.Id, before.Beat, playback, after.EndReason, winner);
    }
}
