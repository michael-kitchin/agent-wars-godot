using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Reports;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Replay;

/// <summary>What a step says about the battle that ended just before it.</summary>
/// <remarks>
/// <para>Purpose: A battle's last beat has no step of its own, and the live match showed its losses and its result. Playback shows both on the step that follows.</para>
/// <para>When to use: When playback shows the update of a step.</para>
/// <para>Expected outcome: The result sentence and the last beat's losses, under titles that mark them as the battle's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplayEnding
{
    /// <summary>The title of the section that holds the result sentence, and the start of the battle's other titles.</summary>
    public const string Title = "Battle";

    /// <summary>Builds the update of the battle that ended before a step.</summary>
    /// <remarks>
    /// <para>Purpose: A party reads the result that the live dialog gave it, and anyone else the watcher's sentence.</para>
    /// <para>When to use: For each step that playback shows.</para>
    /// <para>Expected outcome: The sections, or null when no battle ended before the step or there is nothing to say.</para>
    /// <para>Exceptions: Throws <see cref="ArgumentNullException"/> for a missing argument.</para>
    /// </remarks>
    /// <param name="end">The step's <see cref="ReplayFrame.BattleEnd"/>.</param>
    /// <param name="seatOrder">The seats in the order of the sections.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    /// <param name="sideName">Gives a side's name.</param>
    public static ReportText? Of(BattleEndFrame? end, IReadOnlyList<SeatId> seatOrder, SeatId? viewer, Func<Owner, string> sideName)
    {
        ArgumentNullException.ThrowIfNull(seatOrder);
        ArgumentNullException.ThrowIfNull(sideName);
        if (end is null)
        {
            return null;
        }

        BattleView after = BattleOutcome.After(end.View, end.Playback, end.EndReason);
        ImmutableArray<ReportSection>.Builder sections = ImmutableArray.CreateBuilder<ReportSection>();
        if (Sentence(end, after, viewer, sideName) is { } sentence)
        {
            sections.Add(new ReportSection(Title, null, [ReportLine.Of(sentence)]));
        }

        if (BeatReport.Build(new BeatReportInput(end.View, after, end.Playback, viewer, seatOrder, sideName)) is { } losses)
        {
            sections.AddRange(losses.Sections.Select(section => section.Title.Length == 0 ? section : section with { Title = $"{Title}: {section.Title}" }));
        }

        return sections.Count == 0 ? null : new ReportText(sections.ToImmutable());
    }

    /// <summary>Joins two updates into one.</summary>
    /// <remarks>
    /// <para>Purpose: One toast shows an ended battle and the step's own news, in the order in which the live match showed them.</para>
    /// <para>When to use: After both are built.</para>
    /// <para>Expected outcome: The one that exists, both in order, or null when neither does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The update that comes first, or null.</param>
    /// <param name="second">The update that follows, or null.</param>
    public static ReportText? Joined(ReportText? first, ReportText? second) =>
        first is null ? second : second is null ? first : new ReportText([.. first.Sections, .. second.Sections]);

    /// <summary>The result as the live match told it to this viewer.</summary>
    private static string? Sentence(BattleEndFrame end, BattleView after, SeatId? viewer, Func<Owner, string> sideName)
    {
        ImmutableArray<Owner> left = [.. after.Units.Select(unit => unit.Owner).Distinct()];
        if (viewer is { } seat && end.View.Units.Any(unit => unit.Owner == Owner.Of(seat))
            && HumanBattleResult.Of(left, Owner.Of(seat)) is { } own)
        {
            return own;
        }

        string? winner = left.Length == 1 ? sideName(left[0]) : null;

        // The view is the one before the last beat, so its beat number is the number of beats fought.
        return BattleResultTexts.Of(end.EndReason, winner, end.View.Beat, false);
    }
}
