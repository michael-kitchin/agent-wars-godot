using System.Collections.Immutable;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Replays the exported calls of some tools on a workspace for each consultation.</summary>
/// <remarks>
/// <para>Purpose: A tool that changes the workspace must be tested in the order of the consultation, because a later call reads what an earlier one changed.</para>
/// <para>When to use: By the tests of the tools that read and change the match.</para>
/// <para>Expected outcome: The differences between the written answers and the exported ones, as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class ExportedToolRunner
{
    /// <summary>Runs every exported call of the named tools and lists the answers that differ.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each answer, as text, with the reference's.</para>
    /// <para>When to use: By the tool tests.</para>
    /// <para>Expected outcome: An empty list when every answer is equal. Row numbers that a database assigns are replaced by a zero on both sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tools">The tool names and the code that runs each.</param>
    /// <param name="calls">Receives the number of calls compared.</param>
    public static List<string> Differences(IReadOnlyDictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> tools, out int calls) =>
        Differences(tools.Keys, (workspace, call) =>
        {
            JsonNode? arguments = JsonNode.Parse(call.Arguments);
            return ReferenceJson.Write(ToolHexCodes.Gate(call.Name, arguments, workspace.View.Codes) ?? tools[call.Name](arguments, workspace));
        }, out calls);

    /// <summary>Runs every exported call of the named tools through code that answers with text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare the whole tool runner, which answers with the text a model reads.</para>
    /// <para>When to use: By the tool runner test.</para>
    /// <para>Expected outcome: An empty list when every answer is equal. Calls of one consultation run in order on one workspace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="toolNames">The tools whose exported calls are replayed.</param>
    /// <param name="answerOf">The code that answers one call.</param>
    /// <param name="calls">Receives the number of calls compared.</param>
    public static List<string> Differences(IEnumerable<string> toolNames, Func<ConsultWorkspace, ExportedToolCall, string> answerOf, out int calls)
    {
        List<string> differences = [];
        int count = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            IEnumerable<ExportedToolCall> all = toolNames.SelectMany(tool => ExportedConsultations.ToolCalls(match, tool));
            foreach (IGrouping<ExportedAiStep, ExportedToolCall> group in all.GroupBy(call => call.Step))
            {
                ExportedAiStep step = group.Key;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, false), seat);
                foreach (ExportedToolCall call in group.OrderBy(candidate => candidate.Index))
                {
                    count++;
                    string mine = Rows().Replace(answerOf(workspace, call), "$1:0");
                    string wanted = Rows().Replace(call.Answer ?? string.Empty, "$1:0");
                    if (!string.Equals(mine, wanted, StringComparison.Ordinal))
                    {
                        differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName} {call.Name} {call.Arguments}: wanted [{Cut(wanted)}] got [{Cut(mine)}]");
                    }
                }
            }
        }

        calls = count;
        return differences;
    }

    /// <summary>Shortens a long answer for a message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a failure message readable.</para>
    /// <para>When to use: By <c>Differences</c>.</para>
    /// <para>Expected outcome: At most 1500 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static string Cut(string text) => text.Length <= 1500 ? text : text[..1500] + "...";

    /// <summary>Matches the number of a row that a database assigns.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's row numbers are a counter of its database, which the port does not have.</para>
    /// <para>When to use: By <c>Differences</c>.</para>
    /// <para>Expected outcome: A pattern whose first group is the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("(\"(?:entryId|orderId)\"):\\d+")]
    private static partial Regex Rows();
}
