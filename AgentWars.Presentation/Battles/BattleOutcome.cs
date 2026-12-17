using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles;

/// <summary>Works out how a battle stands after the beat that ended it.</summary>
/// <remarks>
/// <para>Purpose: The host sends no final view, so the client plays the last beat towards a board that it works out itself.</para>
/// <para>When to use: When the ending update carries a playback.</para>
/// <para>Expected outcome: The view after the beat, one beat later. It does not apply the beat's rubble, destroyed airports or lowered fortifications.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOutcome
{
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
        ImmutableArray<BattleUnitView> units =
        [
            .. before.Units.Where(unit => !lost.Contains(unit.Id)).Select(unit => unit with { Cell = CellOf(unit, ends) }),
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
