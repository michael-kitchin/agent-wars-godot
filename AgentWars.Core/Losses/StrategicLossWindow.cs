using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Finds the units lost in tactical battles that a turn's notes do not list.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's readStrategicBattleLossesByTurn. A unit that the turn's own notes list, or that an earlier battle row of the turn listed, is not counted again.</para>
/// <para>When to use: When a commander is shown its recent losses.</para>
/// <para>Expected outcome: The battle losses of each turn that has any.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrategicLossWindow
{
    /// <summary>Reads the battle losses by turn.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each briefing.</para>
    /// <para>Expected outcome: A map from turn to the new units lost, in the order of the battle rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The recent notes of the seat.</param>
    /// <param name="battleRows">The seat's battle loss rows.</param>
    public static Dictionary<int, ImmutableArray<LostUnit>> ReadByTurn(IReadOnlyList<TurnNote> rows, IEnumerable<BattleLossRow> battleRows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(battleRows);
        GameLog.Trace("Reading the battle losses of {0} turns", rows.Count);
        Dictionary<int, TurnNote> turnRows = rows.ToDictionary(row => row.TurnNumber);
        Dictionary<int, HashSet<UnitId>> seen = [];
        Dictionary<int, List<LostUnit>> kept = [];
        foreach (BattleLossRow battle in battleRows.Where(battle => turnRows.ContainsKey(battle.TurnNumber)))
        {
            TurnNote turnRow = turnRows[battle.TurnNumber];
            if (!seen.TryGetValue(battle.TurnNumber, out HashSet<UnitId>? known))
            {
                known = [.. LossSummaryJson.Read(turnRow.OwnLossJson).UnitIds().Concat(LossSummaryJson.Read(turnRow.EnemyLossJson).UnitIds())];
                seen[battle.TurnNumber] = known;
            }

            if (!kept.TryGetValue(battle.TurnNumber, out List<LostUnit>? list))
            {
                list = [];
                kept[battle.TurnNumber] = list;
            }

            foreach (string? json in new[] { battle.OwnLossJson, battle.OtherLossJson })
            {
                PlayerLossSummary summary = LossSummaryJson.Read(json);
                foreach (LostUnit unit in LossBuckets.All.SelectMany(bucket => summary.Of(bucket)).Where(unit => unit.Unit is { } id && known.Add(id)))
                {
                    list.Add(unit);
                }
            }
        }

        return kept.Where(pair => pair.Value.Count > 0).ToDictionary(pair => pair.Key, pair => pair.Value.ToImmutableArray());
    }
}
