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
    [Fact]
    public void BroadcastsIsEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SideSectionHeadings.Broadcasts, situation =>
        {
            string? text = BroadcastsSection.Build(situation.Workspace.State, situation.Workspace.Seat, 1);
            return text is null ? string.Empty : HeadingText.ShiftHeadings(text, 1);
        }, out _));
}
