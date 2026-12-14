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
    [Fact]
    public void RecentTurnNotesAreEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SectionHeadings.RecentTurnNotes, situation => HeadingText.WrapLongProseLines(RecentTurnNotesSection.Build(situation.Workspace.View, [])), out _));

    [Fact]
    public void SideRecordsAreEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SideSectionHeadings.SideRecords, situation =>
        {
            string? text = SideRecordsSection.Build(situation.Workspace.View, []);
            return text is null ? string.Empty : HeadingText.ShiftHeadings(text, 1);
        }, out _));
}
