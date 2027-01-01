using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles;

/// <summary>Works out how a battle stands after the beat that ended it.</summary>
/// <remarks>
/// <para>Purpose: A host that sends no final view leaves the client to play the last beat towards a board that it works out itself.</para>
/// <para>When to use: When the ending update carries a playback.</para>
/// <para>Expected outcome: The view after the beat, one beat later. It does not apply the beat's rubble, destroyed airports or lowered fortifications.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOutcome
{
    /// <summary>Picks the view after the beat that ended a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends the ended battle as it stands, with its rubble, airports and fortifications, and a client that was sent none works the view out itself.</para>
    /// <para>When to use: When the ending update carries a playback.</para>
    /// <para>Expected outcome: The sent view with the end reason set, or <see cref="After"/> when none was sent.</para>
    /// <para>Exceptions: <see cref="FormatException"/> when a sub-unit's ID cannot be read and no view was sent.</para>
    /// </remarks>
    /// <param name="sent">The view the host sent, or null.</param>
    /// <param name="before">The last view the client has.</param>
    /// <param name="playback">The playback of the beat that ended the battle.</param>
    /// <param name="reason">Why the battle ended, or null when the notice gave none.</param>
    public static BattleView Choose(BattleView? sent, BattleView before, BeatPlayback playback, BattleEndReason? reason = null) =>
        sent is null ? After(before, playback, reason) : sent with { EndReason = sent.EndReason ?? reason };

    /// <summary>Gives the view as it stands after a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Removes the lost sub-units and those they carried, and moves the others, their cargo included, to where their march or drop ended.</para>
    /// <para>When to use: With the last view and the playback of the beat that ended the battle.</para>
    /// <para>Expected outcome: The view with the beat number one higher and the end reason set.</para>
    /// <para>Exceptions: <see cref="FormatException"/> when a sub-unit's ID cannot be read.</para>
    /// </remarks>
    /// <param name="before">The last view the client has.</param>
    /// <param name="playback">The playback of the beat that ended the battle.</param>
    /// <param name="reason">Why the battle ended, or null when the notice gave none.</param>
    public static BattleView After(BattleView before, BeatPlayback playback, BattleEndReason? reason = null)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(playback);
        HashSet<string> lost = [.. playback.AirRemoved.Concat(playback.RangedRemoved).Concat(playback.MeleeRemoved).Select(unit => unit.Id.ToString())];
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (BattleUnitView unit in before.Units)
            {
                if (unit.EmbarkedOn is { } carrier && lost.Contains(carrier) && lost.Add(unit.Id))
                {
                    changed = true;
                }
            }
        }

        Dictionary<string, HexCell> ends = [];
        foreach (PlaybackMarch march in playback.LeadMoves.Concat(playback.OpposingMoves))
        {
            ends[march.Unit.ToString()] = march.To;
        }

        foreach (AirStrikeMove move in playback.StrikeMoves)
        {
            ends[move.Unit.ToString()] = move.ReturnsToBase ? move.From : move.Target;
        }

        foreach (AirDropMove move in playback.DropMoves)
        {
            ends[move.Unit.ToString()] = move.ReturnsToBase ? move.From : move.Target;
            foreach (SubUnitId infantry in move.Infantry)
            {
                ends[infantry.ToString()] = move.Target;
            }
        }

        // Cargo rides to where its carrier ends, unless its own march or drop says otherwise.
        Dictionary<string, int> worn = playback.Damaged.GroupBy(row => row.Unit.ToString(), StringComparer.Ordinal).ToDictionary(rows => rows.Key, rows => rows.Count(), StringComparer.Ordinal);
        ImmutableArray<BattleUnitView> units =
        [
            .. before.Units.Where(unit => !lost.Contains(unit.Id)).Select(unit => unit with { Cell = CellOf(unit, ends), StepsLost = unit.StepsLost + worn.GetValueOrDefault(unit.Id) }),
        ];
        return before with { Beat = before.Beat + 1, Units = units, EndReason = reason };
    }

    private static HexCell CellOf(BattleUnitView unit, Dictionary<string, HexCell> ends)
    {
        if (ends.TryGetValue(unit.Id, out HexCell own))
        {
            return own;
        }

        return unit.EmbarkedOn is { } carrier && ends.TryGetValue(carrier, out HexCell ridden) ? ridden : unit.Cell;
    }
}
