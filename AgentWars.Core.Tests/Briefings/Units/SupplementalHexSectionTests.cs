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
    /// <summary>The Supplemental Hex Intelligence section equals the exported one in every situation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the terrain bullets of the hexes that hold other sides' units against the reference's prompts. A situation with no such hexes writes no section.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SupplementalHexIntelligenceIsEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SectionHeadings.SupplementalHexIntelligence, situation => SupplementalHexSection.Build(situation.Workspace), out _));
}
