using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Notes;

/// <summary>Writes the Recent Turn Notes section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>recentTurnNotesSection.ts</c> for the strategic scope: the strategy the commander wrote and the losses of each of the last turns.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text, or an empty text when no recent turn has a note or a loss.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecentTurnNotesSection
{
    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Writes a block for each recent turn that has a strategy or a loss, with the legend above them. Every block but the latest is capped at twelve loss groups.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section at the sub-heading level, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="battleRows">The battle loss rows of the match, none until tactical battles are ported.</param>
    public static string Build(CommanderView view, IEnumerable<BattleLossRow> battleRows)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(battleRows);
        MatchSeat own = view.State.Seats.First(seat => seat.Id == view.Seat);
        ImmutableArray<CombatRecordTurn> turns = TurnNoteHistory.CombatRecordTurns(own.Memory.TurnNotes, view.State.TurnNumber, battleRows);
        ImmutableArray<TurnNote> notes = TurnNoteHistory.Recent(own.Memory.TurnNotes, view.State.TurnNumber);
        List<(TurnNote Note, CombatRecordTurn Turn)> rows = [];
        for (int index = 0; index < notes.Length; index++)
        {
            bool hasContent = !string.IsNullOrWhiteSpace(notes[index].StrategyText) || HasLoss(turns[index].OwnLosses) || HasLoss(turns[index].OtherLosses);
            if (hasContent || !turns[index].BattleLosses.IsEmpty)
            {
                rows.Add((notes[index], turns[index]));
            }
        }

        if (rows.Count == 0)
        {
            return string.Empty;
        }

        LossNaming naming = new(Owner.Of(view.Seat), view.State.Seats, cell => view.Codes.Code(cell));
        List<(string Text, bool HasLossLines, bool HasBattle)> blocks = [.. rows.Select((row, index) =>
        {
            List<string> lossLines = RecentTurnLossLines.Build(naming, row.Turn, index == rows.Count - 1 ? null : RecentTurnLossLines.GroupLinesMax);
            string strategy = string.IsNullOrWhiteSpace(row.Note.StrategyText) ? "(none)" : row.Note.StrategyText.Trim();
            List<string> lines = [$"Turn {row.Note.TurnNumber}:", $"- Strategy: {strategy}", .. lossLines];
            return (string.Join('\n', lines), lossLines.Count > 0, !row.Turn.BattleLosses.IsEmpty);
        })];
        string legendText = blocks.Any(block => block.HasBattle) ? $"{RecentTurnLossLines.Legend} {RecentTurnLossLines.BattleLegend}" : RecentTurnLossLines.Legend;
        string legend = blocks.Any(block => block.HasLossLines) ? $"{legendText}\n\n" : string.Empty;
        return $"{HeadingText.Sub(SectionHeadings.RecentTurnNotes)}\n\n{legend}{string.Join("\n\n", blocks.Select(block => block.Text))}";
    }

    /// <summary>Tells whether a summary holds any loss.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's playerHasAnyLoss.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: True when any bucket has a unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    private static bool HasLoss(PlayerLossSummary summary) => LossBuckets.All.Any(bucket => !summary.Of(bucket).IsEmpty);
}
