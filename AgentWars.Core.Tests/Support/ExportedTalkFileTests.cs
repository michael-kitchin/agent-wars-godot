using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the exported talk files read and hold the totals that the message tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated export before a talk, prompt or turn test misreports, and keeps secrets and paths out of the files.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals that were checked when the export was written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ExportedTalkFileTests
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

    /// <summary>Lists every step of the four matches.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the walk over the steps between the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 253 steps in play order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<ExportedAiStep> AllSteps() =>
        [.. ExportedTalk.MatchNames.SelectMany(name => ExportedTalk.Match(name).Steps)];

    /// <summary>The spoken parts of every talk step.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the walk over the talks between the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 98 talks of 36 talk steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<JsonElement> Talks() =>
        [.. AllSteps().Where(step => step.Kind == "talk").SelectMany(step => step.Json.GetProperty("spoken").EnumerateArray())];

    /// <summary>The totals of steps of each kind and the case counts.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts that the plan states for the export.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 36 turns, 36 talk steps, 106 consultations, 36 gathers, 15 drafts, 15 sends, 7 option changes, one loss and one coup, and the case counts of the manifest.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFilesHoldTheirStepsOfEveryKind()
    {
        ImmutableArray<ExportedAiStep> all = AllSteps();
        Dictionary<string, int> counts = all.GroupBy(step => step.Kind, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        Assert.Equal(
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["options"] = 7, ["talk"] = 36, ["consult"] = 106, ["gather"] = 36, ["drafts"] = 15, ["send"] = 15, ["losses"] = 1, ["coup"] = 1, ["turn"] = 36,
            }.OrderBy(pair => pair.Key, StringComparer.Ordinal),
            counts.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.Equal([80, 83, 62, 32], ExportedTalk.MatchNames.Select(name => ExportedTalk.Match(name).Steps.Length + 1));
    }

    /// <summary>The talks, their modes and their outcomes.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts of talks that the prompt, request and reply tests rely on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 98 talks, of which 85 spoke, 7 had a reply that could not be read and 6 failed. The mode is <c>all</c> in 29 talk steps, <c>human_only</c> in 5 and <c>off</c> in 2.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheTalksHoldTheirOutcomes()
    {
        ImmutableArray<JsonElement> talks = Talks();
        ImmutableArray<ExportedAiStep> steps = [.. AllSteps().Where(step => step.Kind == "talk")];

        Assert.Equal(98, talks.Length);
        Assert.Equal(85, talks.Count(talk => talk.GetProperty("result").GetProperty("kind").GetString() == "spoke"));
        Assert.Equal(7, talks.Count(talk => talk.GetProperty("result").TryGetProperty("reason", out JsonElement reason)
            && reason.GetString() == "unparsed"));
        Assert.Equal(6, talks.Count(talk => talk.TryGetProperty("refused", out _)));
        string[] modes = ["all", "human_only", "off"];
        Assert.Equal([29, 5, 2], modes.Select(mode => steps.Count(step => step.Json.GetProperty("mode").GetString() == mode)));
    }

    /// <summary>What the replies of the talks recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts of messages, stances, agreement entries and dropped entries.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 119 messages, 132 stances, 134 agreement entries and 104 dropped entries in the replies that spoke.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheRepliesHoldTheirMessagesStancesAndAgreements()
    {
        JsonElement[] replies = [.. Talks().Select(talk => talk.GetProperty("result")).Where(result => result.GetProperty("kind").GetString() == "spoke").Select(result => result.GetProperty("reply"))];

        Assert.Equal(119, replies.Sum(reply => reply.GetProperty("messages").GetArrayLength()));
        Assert.Equal(132, replies.Sum(reply => reply.GetProperty("stances").GetArrayLength()));
        Assert.Equal(134, replies.Sum(reply => reply.GetProperty("agreements").GetArrayLength()));
        Assert.Equal(104, replies.Sum(reply => reply.GetProperty("droppedCount").GetInt32()));
    }

    /// <summary>The draft actions and the messages they sent.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts of the human's drafts that the draft tests rely on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 28 drafts accepted, 19 refused as no longer in the match, 2 refused as empty, 9 cancelled, and 13 messages sent.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheDraftStepsHoldTheirActions()
    {
        JsonElement[] actions = [.. AllSteps().Where(step => step.Kind == "drafts").SelectMany(step => step.Json.GetProperty("actions").EnumerateArray())];
        JsonElement[] staged = [.. actions.Where(action => action.GetProperty("action").GetString() == "stage")];

        Assert.Equal(28, staged.Count(action => action.GetProperty("result").GetProperty("success").GetBoolean()));
        Assert.Equal(19, staged.Count(action => Reason(action) == "That side is no longer in the match."));
        Assert.Equal(2, staged.Count(action => Reason(action) == "Type a message first."));
        Assert.Equal(9, actions.Count(action => action.GetProperty("action").GetString() == "cancel"));
        Assert.Equal(13, AllSteps().Where(step => step.Kind == "send").Sum(step => step.Json.GetProperty("sent").GetInt32()));
    }

    /// <summary>Returns why a draft was refused.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the reason of a refused draft, or nothing for an accepted one.</para>
    /// <para>When to use: By <see cref="TheDraftStepsHoldTheirActions"/>.</para>
    /// <para>Expected outcome: The reason text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">A <c>stage</c> action of a drafts step.</param>
    private static string? Reason(JsonElement action) =>
        action.GetProperty("result").TryGetProperty("reason", out JsonElement reason) ? reason.GetString() : null;

    /// <summary>Joins the places of every prompt back into text.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that places in the line table join back into whole prompts and requests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every consultation and every talk prompt starts with the system heading, no text holds <c>\r</c>, and every request is not empty.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void PromptsJoinBackIntoText()
    {
        foreach (ExportedAiStep step in AllSteps().Where(step => step.Kind == "consult"))
        {
            JsonElement[] messages = [.. step.Json.GetProperty("prompt").EnumerateArray()];
            Assert.Equal("system", messages[0][0].GetString());
            string system = ExportedTalk.Text(messages[0][1]);
            Assert.StartsWith("# Your Command", system, StringComparison.Ordinal);
            Assert.DoesNotContain('\r', system);
        }

        foreach (JsonElement talk in Talks())
        {
            JsonElement[] messages = [.. talk.GetProperty("prompt").EnumerateArray()];
            Assert.Equal("system", messages[0][0].GetString());
            Assert.DoesNotContain('\r', ExportedTalk.Text(messages[0][1]));
            Assert.NotEmpty(ExportedTalk.Text(talk.GetProperty("request")));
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
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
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

        foreach (JsonElement talk in Talks())
        {
            Assert.DoesNotContain("sk-or-", ExportedTalk.Text(talk.GetProperty("request")), StringComparison.OrdinalIgnoreCase);
        }
    }
}
