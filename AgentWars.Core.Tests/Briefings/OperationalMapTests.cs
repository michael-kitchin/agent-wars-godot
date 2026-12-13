using System.Text.RegularExpressions;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Map;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings;

/// <summary>Compares the Operational Map section with the exported situations.</summary>
/// <remarks>
/// <para>Purpose: Proves that the window, patches, projection and drawing equal the reference's in every exported consultation.</para>
/// <para>When to use: Part of the briefing tests.</para>
/// <para>Expected outcome: Every section, up to its table of best options, is equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class OperationalMapTests
{
    /// <summary>Writes each section from the state before its consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The targets of the window come from the exported table, which lists the same hexes the reference passed.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedSectionIsEqual()
    {
        int compared = 0;
        List<string> differences = [];
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                string? wanted = Exported(step);
                if (wanted is null)
                {
                    continue;
                }

                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                CommanderView view = CommanderView.For(map, state, seat);
                HashSet<HexCell> drawn = [.. DrawnCodes(wanted).Select(view.Codes.Cell)];
                HashSet<HexCell> baseWindow = [.. StrategicMapWindow.Select([.. map.Hexes.Keys], view.Units.Where(unit => unit.Owner.Seat == seat).Select(unit => unit.Cell).Concat(StrategicMapWindow.VisibleEnemyCells(view)), StrategicMapWindow.ControlledCityCells(view))];
                List<HexCell> targets = [.. drawn.Where(cell => !baseWindow.Contains(cell))];
                List<string> listed = [.. TargetCodes(Find(step, "### Best Options This Turn"))];
                if (listed.Any(code => !drawn.Contains(view.Codes.Cell(code))))
                {
                    differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}: a listed target is not drawn");
                }

                if (baseWindow.SetEquals(drawn) is false && targets.Count == 0 && drawn.Count > 0 && baseWindow.Count > 0)
                {
                    differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}: the exported window lacks hexes of the base window");
                }

                string mine = OperationalMapSection.Build(view, targets, wanted.Contains("Call get_map(", StringComparison.Ordinal)).TrimEnd();
                compared++;
                if (!string.Equals(mine, wanted.TrimEnd(), StringComparison.Ordinal))
                {
                    differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}:\n--- wanted\n{wanted}\n--- got\n{mine}");
                }
            }
        }

        Assert.Equal(140, compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First:\n" + string.Join("\n=====\n", differences.Take(1)));
    }

    /// <summary>Finds a section in the messages of a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing sits in one of the user messages.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The text under the heading, or null when no message has it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported consultation.</param>
    /// <param name="heading">The heading line.</param>
    private static string? Find(ExportedAiStep step, string heading) => Enumerable.Range(0, step.Json.GetProperty("prompt").GetArrayLength())
        .Select(position => ExportedConsultations.Section(ExportedConsultations.PromptMessage(step, position), heading))
        .FirstOrDefault(text => text is not null);

    /// <summary>Cuts the section out of a consultation's situation text.</summary>
    /// <remarks>
    /// <para>Purpose: The section ends where the table of best options begins.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The text from the heading, or null when the consultation has no map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported consultation.</param>
    private static string? Exported(ExportedAiStep step)
    {
        string? text = Find(step, "## Operational Map");
        if (text is null)
        {
            return null;
        }

        int table = text.IndexOf("### Best Options This Turn", StringComparison.Ordinal);
        return "## Operational Map\n" + (table < 0 ? text : text[..table]);
    }

    /// <summary>Lists the codes that the exported drawings show.</summary>
    /// <remarks>
    /// <para>Purpose: A target that the table does not list can still widen the window, because the table keeps only the best rows of each unit. Until the options are ported, the hexes beyond the units' disks, cities and listed targets are taken from the drawing itself.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The codes of the code lines inside the fences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="section">The exported section.</param>
    private static IEnumerable<string> DrawnCodes(string section)
    {
        bool fenced = false;
        int line = 0;
        foreach (string text in section.Split('\n'))
        {
            if (text.StartsWith("```", StringComparison.Ordinal))
            {
                fenced = !fenced;
                line = 0;
                continue;
            }

            if (fenced && line++ % 2 == 0)
            {
                foreach (string code in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    yield return code;
                }
            }
        }
    }

    /// <summary>Lists the codes of the Target Hexes column of the table.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's window includes every hex that an option targets.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The codes, in row order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="table">The text of the table section, or null.</param>
    private static IEnumerable<string> TargetCodes(string? table) => table is null
        ? []
        : table.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(2).Select(line => line.Split('|')[3].Trim()).SelectMany(cell => CodePattern().Matches(cell).Select(found => found.Value)).Distinct(StringComparer.Ordinal);

    /// <summary>Matches a hex code.</summary>
    /// <remarks>
    /// <para>Purpose: A cell of the table may list several codes.</para>
    /// <para>When to use: By <see cref="TargetCodes"/>.</para>
    /// <para>Expected outcome: A pattern for two capital letters or digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("[A-Z0-9]{2}")]
    private static partial Regex CodePattern();
}
