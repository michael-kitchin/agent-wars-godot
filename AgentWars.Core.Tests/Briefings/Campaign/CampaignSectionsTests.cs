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
    /// <summary>The Campaign Objective section equals the exported one in every situation that has a plan.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the wording of the campaign objective against the reference's prompts. A situation without a plan writes no section, as the reference does.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: More than 100 situations are compared and none differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CampaignObjectiveIsEqual()
    {
        List<string> differences = SituationSections.Differences(SectionHeadings.CampaignObjective, situation => situation.Plan is { } plan ? HeadingText.ShiftHeadings(CampaignObjectiveSection.Build(situation.Workspace.View, plan), 1) : string.Empty, out int compared);
        Assert.True(compared > 100);
        SituationSections.AssertNone(differences);
    }

    /// <summary>The Posture section, with the fit lines, equals the exported one when orders are enabled.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the stored posture text and the fit lines that <see cref="PostureFit"/> adds from the seat's view.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text. Situations with orders off write no section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>The Scenario Progress section equals the exported one in every situation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the scenario progress text, which every briefing carries, against the reference's prompts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ScenarioProgressIsEqual()
    {
        List<string> differences = SituationSections.Differences(SectionHeadings.ScenarioProgress, situation => HeadingText.ShiftHeadings(ScenarioProgressSection.Build(situation.Workspace.View), 1), out _);
        SituationSections.AssertNone(differences);
    }
}
