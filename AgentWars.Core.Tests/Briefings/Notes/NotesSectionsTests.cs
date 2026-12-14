using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Tests.Briefings.Notes;

/// <summary>Compares the Recent Turn Notes and Side Records sections with the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: The loss lines and the records are counted by the game, and their text must equal the reference's in all exported situations.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No differences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NotesSectionsTests
{
    /// <summary>The Recent Turn Notes section equals the exported one in every situation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the loss lines and notes, which come from game counts, against the reference's prompts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text after long lines are wrapped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RecentTurnNotesAreEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SectionHeadings.RecentTurnNotes, situation => HeadingText.WrapLongProseLines(RecentTurnNotesSection.Build(situation.Workspace.View, [])), out _));

    /// <summary>The Side Records section equals the exported one in every situation that has records.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the per-side records against the reference's prompts. A situation with no records writes no section.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideRecordsAreEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SideSectionHeadings.SideRecords, situation =>
        {
            string? text = SideRecordsSection.Build(situation.Workspace.View, []);
            return text is null ? string.Empty : HeadingText.ShiftHeadings(text, 1);
        }, out _));
}
