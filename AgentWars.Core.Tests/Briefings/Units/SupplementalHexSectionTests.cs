using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Tests.Briefings.Units;

/// <summary>Compares the Supplemental Hex Intelligence section with the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: The terrain bullets of the hexes that hold other sides' units must equal the reference's.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No differences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SupplementalHexSectionTests
{
    [Fact]
    public void SupplementalHexIntelligenceIsEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SectionHeadings.SupplementalHexIntelligence, situation => SupplementalHexSection.Build(situation.Workspace), out _));
}
