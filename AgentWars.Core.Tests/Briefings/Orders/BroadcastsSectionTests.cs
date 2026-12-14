using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Tests.Briefings.Orders;

/// <summary>Compares the Broadcasts section with the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: Every commander reads the last broadcasts of every side, and the text must equal the reference's.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No differences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BroadcastsSectionTests
{
    /// <summary>The Broadcasts section equals the exported one in every situation that has broadcasts.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the text of the sides' last broadcasts, as one seat sees them, against the reference's prompts. A situation with none writes no section.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BroadcastsIsEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SideSectionHeadings.Broadcasts, situation =>
        {
            string? text = BroadcastsSection.Build(situation.Workspace.State, situation.Workspace.Seat, 1);
            return text is null ? string.Empty : HeadingText.ShiftHeadings(text, 1);
        }, out _));
}
