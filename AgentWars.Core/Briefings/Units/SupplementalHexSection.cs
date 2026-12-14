using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Units;

/// <summary>Writes the Supplemental Hex Intelligence section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildSupplementalHexIntelligenceBlock</c> and the hex half of the precomputation: the terrain and passability of every hex that holds a unit of another side, without a tool call.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text, or an empty text when no unit of another side is visible.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SupplementalHexSection
{
    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Runs assess_hex for each distinct hex of the visible units of other sides, in the order of the unit list, and writes one bullet for each.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public static string Build(ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        CommanderView view = workspace.View;
        Owner own = Owner.Of(view.Seat);
        List<string> bullets = [];
        foreach (HexCell cell in view.Units.Where(unit => unit.Owner != own).Select(unit => unit.Cell).Distinct())
        {
            JsonObject answer = AssessHexTool.Run(new JsonObject { ["position"] = view.Codes.Code(cell) }, workspace);
            if (!string.Equals(JsonFields.Text(answer, "status"), "ok", StringComparison.Ordinal))
            {
                continue;
            }

            string terrain = JsonFields.Text(answer, "terrain") ?? "unknown";
            string passableBy = string.Join(", ", JsonFields.Texts(answer, "passableBy"));
            string[] notes = [.. JsonFields.Texts(answer, "strategicNotes")];
            string noteText = notes.Length > 0 ? $" notes: {string.Join("; ", notes)}" : string.Empty;
            string origin = JsonFields.Text(answer, "origin") is { } place ? $"; origin {place}" : string.Empty;
            bullets.Add($"- {view.Codes.Code(cell)}: terrain {terrain}; passableBy: {(passableBy.Length > 0 ? passableBy : "unknown")}{origin}{noteText}");
        }

        return bullets.Count == 0 ? string.Empty : $"{HeadingText.Sub(SectionHeadings.SupplementalHexIntelligence)}\n\n{string.Join('\n', bullets)}";
    }
}
