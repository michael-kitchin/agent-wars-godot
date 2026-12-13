using System.Collections.Immutable;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the exported consultation files read and hold the totals that the commander tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated export before a prompt, tool or turn test misreports, and keeps secrets and paths out of the files.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals that were checked when the export was written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ExportedAiFileTests
{
    /// <summary>Matches a drive path or a user folder in text.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a machine path that must not be committed.</para>
    /// <para>When to use: By <see cref="NoFileHoldsASecretOrAPath"/>.</para>
    /// <para>Expected outcome: A match for <c>C:\</c>, <c>f:/</c> at a word start, or <c>/Users/</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z]:[\\/]|/Users/", RegexOptions.None, matchTimeoutMilliseconds: 60000)]
    private static partial Regex MachinePath();

    /// <summary>Lists every consultation of the four matches.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the walk over the steps between the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 140 steps of kind <c>consult</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<ExportedAiStep> Consultations() =>
        [.. ExportedAi.MatchNames.SelectMany(name => ExportedAi.Match(name).Steps).Where(step => step.Kind == "consult")];

    /// <summary>The totals of steps, consultations, requests and tool calls.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts that the plan states for the export.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 50 turns, 140 consultations, 255 model requests, 931 tool calls of 13 tools, and the case counts of the manifest.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFilesHoldTheirTotals()
    {
        ImmutableArray<ExportedAiStep> all = [.. ExportedAi.MatchNames.SelectMany(name => ExportedAi.Match(name).Steps)];
        ImmutableArray<ExportedAiStep> consultations = Consultations();
        IEnumerable<string> tools = consultations
            .SelectMany(step => step.Json.GetProperty("exchanges").EnumerateArray())
            .Select(exchange => exchange.GetProperty("reply"))
            .Where(reply => reply.TryGetProperty("tool_calls", out JsonElement calls) && calls.ValueKind == JsonValueKind.Array)
            .SelectMany(reply => reply.GetProperty("tool_calls").EnumerateArray())
            .Select(call => call.GetProperty("function").GetProperty("name").GetString() ?? string.Empty);

        Assert.Equal(50, all.Count(step => step.Kind == "turn"));
        Assert.Equal(50, all.Count(step => step.Kind == "gather"));
        Assert.Equal([1, 1], [all.Count(step => step.Kind == "losses"), all.Count(step => step.Kind == "coup")]);
        Assert.Equal(140, consultations.Length);
        Assert.Equal(255, consultations.Sum(step => step.Json.GetProperty("exchanges").GetArrayLength()));
        Assert.Equal(931, tools.Count());
        Assert.Equal(13, tools.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal([61, 61, 93, 31], ExportedAi.MatchNames.Select(name => ExportedAi.Match(name).Steps.Length + 1));
    }

    /// <summary>The tables after the last step of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that applying all changes in order is repeatable and that each step starts where the one before ended.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: For every step, the tables before equal the tables after the step before, and a table that is not in the changes keeps its rows.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EachStepStartsWhereTheOneBeforeEnded()
    {
        foreach (string name in ExportedAi.MatchNames)
        {
            ImmutableArray<ExportedAiStep> steps = ExportedAi.Match(name).Steps;
            for (int index = 1; index < steps.Length; index++)
            {
                Assert.Same(steps[index - 1].After, steps[index].Before);
            }

            foreach (ExportedAiStep step in steps)
            {
                JsonElement changes = step.Json.TryGetProperty("changes", out JsonElement found) ? found : default;
                foreach (string table in step.Before.Rows.Keys.Where(table => changes.ValueKind != JsonValueKind.Object || !changes.TryGetProperty(table, out _)))
                {
                    Assert.Equal(step.Before.Rows[table], step.After.Rows[table]);
                }
            }
        }
    }

    /// <summary>The texts of the prompts.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that places in the line table join back into whole prompts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every consultation has a system prompt that starts with the same heading and a non-empty briefing, and no text holds <c>\r</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void PromptsJoinBackIntoText()
    {
        foreach (ExportedAiStep step in Consultations())
        {
            JsonElement[] messages = [.. step.Json.GetProperty("prompt").EnumerateArray()];
            Assert.Equal("system", messages[0][0].GetString());
            string system = ExportedAi.Text(messages[0][1]);
            Assert.StartsWith("# Your Command", system, StringComparison.Ordinal);
            Assert.DoesNotContain('\r', system);
            Assert.All(messages.Skip(1), message => Assert.NotEmpty(ExportedAi.Text(message[1])));
        }
    }

    /// <summary>Searches every line and row for a key or a machine path.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps secrets and personal paths out of the committed export.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No line, row or step holds <c>sk-or-</c>, <c>openrouter_api_key</c>, a drive path or <c>/Users/</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoFileHoldsASecretOrAPath()
    {
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            IEnumerable<string> texts = match.Steps.Select(step => step.Json.GetRawText())
                .Append(match.Setup.GetRawText())
                .Concat(match.Steps[0].Before.Rows.Values.SelectMany(rows => rows).Select(row => row.GetRawText()));
            foreach (string text in texts)
            {
                Assert.DoesNotContain("sk-or-", text, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("openrouter_api_key", text, StringComparison.OrdinalIgnoreCase);
                Assert.False(MachinePath().IsMatch(text), $"{name}: a machine path in {text[..Math.Min(80, text.Length)]}");
            }
        }

        foreach (ExportedAiStep step in Consultations())
        {
            string request = ExportedAi.Text(step.Json.GetProperty("request"));
            Assert.DoesNotContain("sk-or-", request, StringComparison.OrdinalIgnoreCase);
        }
    }
}
