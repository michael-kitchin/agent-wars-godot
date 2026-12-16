using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the exported battle consultation files read and hold the totals that the battle AI tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated export before a prompt, tool, reply or beat test misreports, and keeps secrets, paths and real model ids out of the files.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals that were checked when the export was written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ExportedBattleAiFileTests
{
    /// <summary>The six tools that a battle offers.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tools that the export must have called.</para>
    /// <para>When to use: By <see cref="EveryBattleToolIsCalledAtLeastTwice"/>.</para>
    /// <para>Expected outcome: Six names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] BattleTools = ["plan_route", "check_distance", "get_map", "rules", "assess_unit", "estimate_combat"];

    /// <summary>Matches a drive path, a user folder or a scratch folder in text.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a machine path that must not be committed.</para>
    /// <para>When to use: By <see cref="NoFileHoldsASecretOrAPath"/>.</para>
    /// <para>Expected outcome: A match for <c>C:\</c>, <c>f:/</c> at a word start, <c>/Users</c> or <c>AppData</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z]:[\\/]|/Use[r]s/|AppData", RegexOptions.None, matchTimeoutMilliseconds: 60000)]
    private static partial Regex MachinePath();

    /// <summary>Lists every step of the four matches.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the walk over the steps between the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 61 steps in play order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<ExportedAiStep> AllSteps() =>
        [.. ExportedBattleAi.MatchNames.SelectMany(name => ExportedBattleAi.Match(name).Steps)];

    /// <summary>Lists the consultation steps of the four matches.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the walk over the consultations between the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 21 consultations, none in the Neutral match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<ExportedAiStep> Consultations() => [.. AllSteps().Where(step => step.Kind == "consult")];

    /// <summary>The steps of each kind, by match.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts that the plan states for the export.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 4 starts, 10 talks, 21 consultations, 15 beats, 11 after-beat steps and 4 ends, and 18, 13, 28 and 10 lines in the match files.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFilesHoldTheirStepsOfEveryKind()
    {
        Dictionary<string, int> counts = AllSteps().GroupBy(step => step.Kind, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        Assert.Equal(
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["start"] = 4, ["talk"] = 10, ["consult"] = 21, ["beat"] = 15, ["afterBeat"] = 11, ["end"] = 4,
            }.OrderBy(pair => pair.Key, StringComparer.Ordinal),
            counts.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.Equal([18, 13, 28, 10], ExportedBattleAi.MatchNames.Select(name => ExportedBattleAi.Match(name).Steps.Length + 1));
    }

    /// <summary>Why each battle ended.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that each of the four matches reached a battle and that the endings are of different kinds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The duel ends quiet, the truce match by an exit, and the player and Neutral matches at the beat limit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EachMatchReachesABattleAndEndsItsOwnWay()
    {
        string?[] reasons = [.. ExportedBattleAi.MatchNames.Select(name =>
            ExportedBattleAi.Match(name).Steps.Single(step => step.Kind == "end").Json.GetProperty("reason").GetString())];

        Assert.Equal(["quiet", "exit", "beats", "beats"], reasons);
        Assert.All(ExportedBattleAi.MatchNames, name => Assert.Single(ExportedBattleAi.Match(name).Steps, step => step.Kind == "start"));
    }

    /// <summary>The tools that the scripted model called.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that every battle tool has golden requests and replies to port against.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each of the six tools is called at least twice, and no other tool is called.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryBattleToolIsCalledAtLeastTwice()
    {
        Dictionary<string, int> calls = BattleTools.ToDictionary(name => name, _ => 0, StringComparer.Ordinal);
        foreach (JsonElement reply in Consultations().SelectMany(step => step.Json.GetProperty("exchanges").EnumerateArray()).Select(exchange => exchange.GetProperty("reply")))
        {
            JsonElement parsed = reply.ValueKind == JsonValueKind.String ? JsonDocument.Parse(reply.GetString()!).RootElement : reply;
            if (!parsed.TryGetProperty("tool_calls", out JsonElement toolCalls))
            {
                continue;
            }

            foreach (JsonElement call in toolCalls.EnumerateArray())
            {
                string name = call.GetProperty("function").GetProperty("name").GetString()!;
                Assert.True(calls.ContainsKey(name), $"The battle offers no tool {name}.");
                calls[name]++;
            }
        }

        Assert.All(calls, pair => Assert.True(pair.Value >= 2, $"{pair.Key} was called {pair.Value} times."));
    }

    /// <summary>The talks of the battles.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the talk modes of a battle are covered, including the talk that has no one to write to.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The Neutral and duel matches have no talk, the truce match has talks in mode <c>all</c>, and the player match has seven talks in mode <c>human_only</c>, each silent with <c>no_recipients</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheTalksCoverTheModesOfABattle()
    {
        ImmutableArray<ExportedAiStep> player = [.. ExportedBattleAi.Match("player").Steps.Where(step => step.Kind == "talk")];
        Assert.Equal(7, player.Length);
        Assert.All(player, step =>
        {
            Assert.Equal("human_only", step.Json.GetProperty("mode").GetString());
            Assert.All(step.Json.GetProperty("spoken").EnumerateArray(), talk =>
                Assert.Equal("no_recipients", talk.GetProperty("result").GetProperty("reason").GetString()));
        });

        ImmutableArray<ExportedAiStep> truce = [.. ExportedBattleAi.Match("truce").Steps.Where(step => step.Kind == "talk")];
        Assert.Equal(3, truce.Length);
        Assert.All(truce, step => Assert.Equal("all", step.Json.GetProperty("mode").GetString()));
        Assert.DoesNotContain(ExportedBattleAi.Match("duel").Steps, step => step.Kind == "talk");
        Assert.DoesNotContain(ExportedBattleAi.Match("neutral").Steps, step => step.Kind is "talk" or "consult");
    }

    /// <summary>The dropped parts of the replies.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the forbidden fields, bad targets and clamped moves are covered.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Some reply lost a production order, a memory update, a missile launch and a standing order, and one reply could not be read.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheRepliesHoldTheirDroppedAndUnreadableParts()
    {
        string reasons = string.Join('\n', Consultations().SelectMany(step => step.Json.GetProperty("answer").TryGetProperty("dropReasons", out JsonElement list) ? list.EnumerateArray().Select(item => item.ToString()) : []));

        Assert.Contains("production tool group is disabled", reasons, StringComparison.Ordinal);
        Assert.Contains("memoryUpdates dropped", reasons, StringComparison.Ordinal);
        Assert.Contains("missileLaunches dropped", reasons, StringComparison.Ordinal);
        Assert.Contains("standing orders cannot be assigned", reasons, StringComparison.Ordinal);
        Assert.Contains("could not be resolved", reasons, StringComparison.Ordinal);
        Assert.Contains("clamped explicit_move", reasons, StringComparison.Ordinal);
        Assert.Contains(Consultations(), step => step.Json.GetProperty("plan").GetProperty("unreadable").GetBoolean());
        Assert.Contains(Consultations(), step => step.Json.GetProperty("plan").GetProperty("exitOnly").GetBoolean());
    }

    /// <summary>The prompts and requests.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that places in the line table join back into whole prompts and requests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every consultation and every talk prompt (a talk with no one to write to has none) starts with a system message, no text holds <c>\r</c>, every request is not empty, and a consultation prompt holds the battle's best options table.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void PromptsJoinBackIntoText()
    {
        foreach (ExportedAiStep step in Consultations())
        {
            JsonElement[] messages = [.. step.Json.GetProperty("prompt").EnumerateArray()];
            Assert.Equal("system", messages[0][0].GetString());
            Assert.DoesNotContain('\r', ExportedBattleAi.Text(messages[0][1]));
            string all = string.Join('\n', messages.Select(message => ExportedBattleAi.Text(message[1])));
            Assert.Contains("### Best Options This Turn", all, StringComparison.Ordinal);
            Assert.NotEmpty(ExportedBattleAi.Text(step.Json.GetProperty("request")));
        }

        foreach (JsonElement talk in AllSteps().Where(step => step.Kind == "talk").SelectMany(step => step.Json.GetProperty("spoken").EnumerateArray()).Where(talk => talk.TryGetProperty("prompt", out _)))
        {
            JsonElement[] messages = [.. talk.GetProperty("prompt").EnumerateArray()];
            Assert.Equal("system", messages[0][0].GetString());
            Assert.DoesNotContain('\r', ExportedBattleAi.Text(messages[0][1]));
            Assert.NotEmpty(ExportedBattleAi.Text(talk.GetProperty("request")));
        }
    }

    /// <summary>Searches every step for a key, a machine path or a model id.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps secrets, personal paths and real model ids out of the committed export.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No step or opening row holds <c>sk-or-</c>, <c>openrouter_api_key</c>, a path, or a <c>model</c> text.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoFileHoldsASecretOrAPath()
    {
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            IEnumerable<string> texts = match.Steps.Select(step => step.Json.GetRawText())
                .Append(match.Setup.GetRawText())
                .Concat(match.Steps[0].Before.Rows.Values.SelectMany(rows => rows).Select(row => row.GetRawText()));
            foreach (string text in texts)
            {
                Assert.DoesNotContain("sk-or-", text, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("openrouter_api_key", text, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("\"model\":\"", text, StringComparison.Ordinal);
                Assert.False(MachinePath().IsMatch(text), $"{name}: a machine path in {text[..Math.Min(80, text.Length)]}");
            }
        }
    }
}
