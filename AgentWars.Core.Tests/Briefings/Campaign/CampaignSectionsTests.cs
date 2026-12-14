using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Briefings.Campaign;

/// <summary>Compares the campaign, posture and scenario progress sections with the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: Each section must equal the reference's text in every exported situation.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No differences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignSectionsTests
{
    [Fact]
    public void CampaignObjectiveIsEqual()
    {
        List<string> differences = SituationSections.Differences(SectionHeadings.CampaignObjective, situation => situation.Plan is { } plan ? HeadingText.ShiftHeadings(CampaignObjectiveSection.Build(situation.Workspace.View, plan), 1) : string.Empty, out int compared);
        Assert.True(compared > 100);
        SituationSections.AssertNone(differences);
    }

    [Fact]
    public void PostureIsEqual()
    {
        List<string> differences = SituationSections.Differences(SectionHeadings.Posture, situation =>
        {
            if (!situation.Flags.OrdersEnabled)
            {
                return string.Empty;
            }

            CommanderView view = situation.Workspace.View;
            StoredPosture? stored = view.State.Seats.First(seat => seat.Id == view.Seat).Memory.Posture;
            return HeadingText.ShiftHeadings(PostureSection.Build(stored, view.State.TurnNumber, true, PostureFit.Lines(PostureFit.Report(view))), 1);
        }, out _);
        SituationSections.AssertNone(differences);
    }

    [Fact]
    public void ScenarioProgressIsEqual()
    {
        List<string> differences = SituationSections.Differences(SectionHeadings.ScenarioProgress, situation => HeadingText.ShiftHeadings(ScenarioProgressSection.Build(situation.Workspace.View), 1), out _);
        SituationSections.AssertNone(differences);
    }
}
