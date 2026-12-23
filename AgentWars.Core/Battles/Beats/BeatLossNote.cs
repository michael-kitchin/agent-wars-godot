using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>What one resolved beat lost, as the commanders' notes keep it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>captureTacticalBeatLossNote</c> without the database write: the battle, the beat and the attributed losses of every owner, with no fog filtering. Storing it with the scope <c>tactical</c> waits for the battle's place in the match file.</para>
/// <para>When to use: Once for each resolved beat, built from its result and playback.</para>
/// <para>Expected outcome: A note whose units carry stand-in IDs of <see cref="TacticalLossIds"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle.</param>
/// <param name="Beat">The beat that resolved, counted from 1.</param>
/// <param name="Losses">Every owner's attributed losses.</param>
public sealed record BeatLossNote(BattleId Battle, int Beat, TurnLossSummary Losses)
{
    /// <summary>Builds the note of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Merges the ranged, ferry and melee casualties by ID, with the melee row winning, and hands the beat's kills, moves and rosters to <see cref="TacticalLosses"/>.</para>
    /// <para>When to use: After a beat resolved.</para>
    /// <para>Expected outcome: The note of the beat that just resolved, which is the battle's beat before the one the result advanced to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The resolved beat.</param>
    /// <param name="playback">The playback of the beat.</param>
    public static BeatLossNote Capture(BeatResult result, BeatPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(playback);
        GameLog.Debug("Capturing the loss note of beat {0} of battle {1}", result.Battle.Beat - 1, result.Battle.Id);
        List<SubUnit> removed = [];
        Dictionary<SubUnitId, int> places = [];
        foreach (SubUnit unit in playback.RangedRemoved.Concat(playback.MeleeRemoved))
        {
            if (places.TryGetValue(unit.Id, out int place))
            {
                removed[place] = unit;
            }
            else
            {
                places[unit.Id] = removed.Count;
                removed.Add(unit);
            }
        }

        var input = new TacticalLossInput
        {
            DirectFire = playback.KillsByDirectFire,
            ReturnFire = playback.KillsByReturnFire,
            Melee = playback.KillsByMelee,
            AirStrike = playback.KillsByAirStrike,
            Removed = [.. removed],
            BeforeFerry = result.AfterMovement.SubUnits,
            After = result.Battle.SubUnits,
            StrikeMoves = playback.StrikeMoves,
            DropMoves = playback.DropMoves,
        };
        return new BeatLossNote(result.Battle.Id, Math.Max(1, result.Battle.Beat - 1), TacticalLosses.Summarize(input));
    }

    /// <summary>Gives the losses a seat's own note keeps.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes each active AI seat its own losses and, apart, everyone else's.</para>
    /// <para>When to use: When the note is stored for a seat.</para>
    /// <para>Expected outcome: The owner's row, or an empty summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public PlayerLossSummary Own(Owner owner) => Losses.For(owner);

    /// <summary>Gives the losses of every other owner, merged.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="Own"/>.</para>
    /// <para>When to use: When the note is stored for a seat.</para>
    /// <para>Expected outcome: The other owners' rows, in order, merged group by group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner to leave out.</param>
    public PlayerLossSummary Others(Owner owner) => PlayerLossSummary.Merge(Losses.ByOwner.Where(row => row.Owner != owner).Select(row => row.Summary));
}
