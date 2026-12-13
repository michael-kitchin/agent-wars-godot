using System.Collections.Immutable;
using AgentWars.Core.Memories;

namespace AgentWars.Core.Losses;

/// <summary>Reads the recent turns of a seat's notes.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's getRecentTurnNotes and readCombatRecordTurns.</para>
/// <para>When to use: When a briefing is built.</para>
/// <para>Expected outcome: The notes before a turn, newest ten, oldest first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TurnNoteHistory
{
    /// <summary>The number of recent notes the reference reads.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's RECENT_TURN_NOTES_LIMIT.</para>
    /// <para>When to use: By Recent.</para>
    /// <para>Expected outcome: Ten.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int RecentLimit = 10;

    /// <summary>Lists the most recent notes before a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The newest notes with a turn number below the given one, up to the limit, oldest first.</para>
    /// <para>When to use: When a briefing is built.</para>
    /// <para>Expected outcome: The notes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notes">The seat's notes.</param>
    /// <param name="beforeTurn">The turn to read before.</param>
    /// <param name="limit">The most notes to return.</param>
    public static ImmutableArray<TurnNote> Recent(ImmutableArray<TurnNote> notes, int beforeTurn, int limit = RecentLimit) =>
        notes.IsDefault ? [] : [.. notes.Where(note => note.TurnNumber < beforeTurn).OrderByDescending(note => note.TurnNumber).Take(limit).Reverse()];

    /// <summary>Reads the turns that a combat record counts.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's readCombatRecordTurns: each recent note with its loss notes parsed and the battle losses it does not list.</para>
    /// <para>When to use: When a briefing is built.</para>
    /// <para>Expected outcome: One entry for each recent note, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notes">The seat's notes.</param>
    /// <param name="currentTurn">The turn being briefed.</param>
    /// <param name="battleRows">The seat's battle loss rows.</param>
    public static ImmutableArray<CombatRecordTurn> CombatRecordTurns(ImmutableArray<TurnNote> notes, int currentTurn, IEnumerable<BattleLossRow> battleRows)
    {
        ImmutableArray<TurnNote> rows = Recent(notes, currentTurn);
        Dictionary<int, ImmutableArray<LostUnit>> battles = StrategicLossWindow.ReadByTurn(rows, battleRows);
        return [.. rows.Select(row => new CombatRecordTurn(row.TurnNumber, LossSummaryJson.Read(row.OwnLossJson), LossSummaryJson.Read(row.EnemyLossJson), battles.GetValueOrDefault(row.TurnNumber, [])))];
    }
}
