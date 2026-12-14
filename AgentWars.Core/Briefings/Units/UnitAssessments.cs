using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;

namespace AgentWars.Core.Briefings.Units;

/// <summary>Assesses every unit of the seat before its prompt is written.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>runUnitAssessments</c> of <c>precomputation.ts</c>: one assess_unit answer, radius 4, for each of the seat's units in natural ID order.</para>
/// <para>When to use: Once for each prompt, and only to write the briefing.</para>
/// <para>Expected outcome: The assessments in the order of the unit IDs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitAssessments
{
    /// <summary>The radius of the assessment.</summary>
    public const int Radius = 4;

    /// <summary>Assesses the seat's units.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the tool for each unit and keeps the answers that report success.</para>
    /// <para>When to use: When the briefing is built.</para>
    /// <para>Expected outcome: The assessments, sorted by unit ID.</para>
    /// <para>Exceptions: An argument null exception when the workspace is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public static ImmutableArray<UnitAssessment> For(ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Assessing the units of {0}", workspace.Seat);
        Owner own = Owner.Of(workspace.Seat);
        List<UnitAssessment> found = [];
        foreach (MatchUnit unit in workspace.View.Units.Where(candidate => candidate.Owner == own).OrderBy(candidate => candidate.Id))
        {
            string id = StoredText.Of(unit.Id);
            JsonObject answer = AssessUnitTool.Run(new JsonObject { ["unitId"] = id, ["radius"] = Radius }, workspace);
            if (answer["status"]?.GetValue<string>() == "ok")
            {
                found.Add(new UnitAssessment(id, answer, workspace.View.Codes));
            }
        }

        return [.. found];
    }
}
