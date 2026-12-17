using System.Collections.Immutable;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Prompts;
using AgentWars.Core.Text;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>Writes the Recent Beat Notes of a battle briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildRecentTurnNotesSection</c> for the scope <c>tactical</c>: the last ten beats before this one, each with its strategy and its loss lines, with loss hexes named in the battle's own codes.</para>
/// <para>When to use: By the battle briefing, between the operational map and the active callbacks.</para>
/// <para>Expected outcome: The section text, or an empty text when no beat has anything to show.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRecentNotes
{
    /// <summary>Writes the section.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the notes before the current beat, drops the beats with nothing to say, and writes the rest the way the strategic section does with the word Beat.</para>
    /// <para>When to use: Once for each battle consultation.</para>
    /// <para>Expected outcome: The section text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="notes">The notes the seat wrote in this battle, in any order.</param>
    /// <param name="orders">True for the orders briefing, whose recorded text starts the Return fire sentence of the legend on a new line. The talk prompt keeps the legend on one line.</param>
    public static string Build(BattleView view, IEnumerable<BattleBeatNote> notes, bool orders = true)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(notes);
        GameLog.Trace("Writing the recent beat notes of battle {0}", view.Battle.Id);
        ImmutableArray<BattleBeatNote> window = [.. notes.Where(note => note.Beat < view.Battle.Beat).OrderByDescending(note => note.Beat).Take(TurnNoteHistory.RecentLimit).Reverse()];
        ImmutableArray<BattleBeatNote> rows = [.. window.Where(note => !string.IsNullOrWhiteSpace(note.StrategyText) || HasLoss(note.OwnLosses) || HasLoss(note.OtherLosses))];
        if (rows.IsEmpty)
        {
            return string.Empty;
        }

        var naming = new LossNaming(view.Own, view.Context.State.Seats, view.Area.TryCode);
        List<(string Text, bool HasLossLines)> blocks = [.. rows.Select((note, index) =>
        {
            var turn = new CombatRecordTurn(note.Beat, note.OwnLosses, note.OtherLosses, []);
            List<string> lossLines = RecentTurnLossLines.Build(naming, turn, index == rows.Length - 1 ? null : RecentTurnLossLines.GroupLinesMax);
            string strategy = string.IsNullOrWhiteSpace(note.StrategyText) ? "(none)" : note.StrategyText.Trim();
            return (string.Join('\n', [$"Beat {note.Beat}:", $"- Strategy: {strategy}", .. lossLines]), lossLines.Count > 0);
        })];
        string legend = blocks.Any(block => block.HasLossLines) ? $"{(orders ? BattleLegend : RecentTurnLossLines.Legend)}\n\n" : string.Empty;
        return $"{HeadingText.Sub(SectionHeadings.RecentBeatNotes)}\n\n{legend}{string.Join("\n\n", blocks.Select(block => block.Text))}";
    }

    /// <summary>The loss legend as a battle prints it.</summary>
    /// <remarks>
    /// <para>Purpose: The recorded battle prompts start the Return fire sentence of the legend on a new line, so the legend is split there.</para>
    /// <para>When to use: In the section when any beat has a loss line.</para>
    /// <para>Expected outcome: The legend with a line feed in place of the space before the Return fire sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string BattleLegend = RecentTurnLossLines.Legend.Replace(" A \"Return fire\" line", "\nA \"Return fire\" line", StringComparison.Ordinal);

    /// <summary>Tells whether a summary holds any loss.</summary>
    /// <remarks>
    /// <para>Purpose: A beat with no strategy and no loss is left out.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: True when any bucket of the summary is not empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    private static bool HasLoss(PlayerLossSummary summary) => LossBuckets.All.Any(bucket => !summary.Of(bucket).IsEmpty);
}
