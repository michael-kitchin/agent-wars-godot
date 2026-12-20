using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the exported matches with battles read, hold the totals that the battle match tests rely on, and keep the order of a turn that has a battle.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated export before a rebuild or comparison misreports, proves that the order of a turn with a battle is the one that the host plays, and keeps secrets and paths out of the files.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals that were checked when the export was written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ExportedBattleMatchFileTests
{
    /// <summary>Matches a drive path, a user folder or a scratch folder in text.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a machine path that must not be committed.</para>
    /// <para>When to use: By <see cref="NoFileHoldsASecretOrAPath"/>.</para>
    /// <para>Expected outcome: A match for <c>C:\</c>, <c>f:/</c> at a word start, <c>/Users</c> or <c>AppData</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z]:[\\/]|/Use[r]s/|AppData", RegexOptions.None, matchTimeoutMilliseconds: 60000)]
    private static partial Regex MachinePath();

    /// <summary>Lists every step of the three matches.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the walk over the steps between the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 373 steps in play order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<ExportedAiStep> AllSteps() =>
        [.. ExportedBattleMatch.MatchNames.SelectMany(name => ExportedBattleMatch.Match(name).Steps)];

    /// <summary>The steps of each kind and the lines of each file.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts that the exporter's coverage check stood on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 22 turns, 75 talks, 157 consultations, 22 gathers, 13 starts, 42 beats, 29 after-beat steps and 13 ends, and 190, 133 and 53 lines in the match files.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFilesHoldTheirStepsOfEveryKind()
    {
        Dictionary<string, int> counts = AllSteps().GroupBy(step => step.Kind, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        Assert.Equal(
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["talk"] = 75, ["consult"] = 157, ["gather"] = 22, ["turn"] = 22, ["start"] = 13, ["beat"] = 42, ["afterBeat"] = 29, ["end"] = 13,
            }.OrderBy(pair => pair.Key, StringComparer.Ordinal),
            counts.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.Equal([190, 133, 53], ExportedBattleMatch.MatchNames.Select(name => ExportedBattleMatch.Match(name).Steps.Length + 1));
        Assert.Equal(AllSteps().Length, counts.Values.Sum());
    }

    /// <summary>The battles, how they ended and who fought them.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the coverage that the exporter checks: 8 battles or more, two end reasons or more, and a battle of a human.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 13 battles: 2 by elimination, 2 by exit, 3 quiet, 4 at the beat limit and 2 by the script's own limit, 11 between commanders and 2 of the human.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheBattlesEndInTheirOwnWays()
    {
        ImmutableArray<ExportedAiStep> ends = [.. AllSteps().Where(step => step.Kind == "end")];

        string[] reasons = ["elimination", "exit", "quiet", "beat_limit", "beats"];
        Assert.Equal([2, 2, 3, 4, 2], reasons.Select(reason => ends.Count(step => step.Json.GetProperty("reason").GetString() == reason)));
        Assert.Equal(11, ends.Count(step => step.Json.GetProperty("mode").GetString() == "plain"));
        Assert.Equal(2, ends.Count(step => step.Json.GetProperty("mode").GetString() == "human"));
    }

    /// <summary>The order of every turn that has a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order that the host plays. A battle starts after the turn that offered it. The strategic talk and consultations of the new turn run while the battle is open and before its first beat. The battle's own talk and consultations come next, then its beats, and the battle ends before the next gather.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every step that names a battle lies between its start and its end, beats count up from 1, no battle is open at the end of a match, and each strategic step of an open battle comes before the battle's first planning consultation.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ABattleOpensBeforeTheNewTurnsConsultationsAndEndsBeforeTheNextGather()
    {
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            string? open = null;
            bool planned = false;
            int beats = 0;
            string previous = string.Empty;
            foreach (ExportedAiStep step in ExportedBattleMatch.Match(name).Steps)
            {
                string? battle = step.Json.TryGetProperty("battle", out JsonElement id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
                switch (step.Kind)
                {
                    case "start":
                        Assert.Null(open);
                        Assert.Equal("turn", previous);
                        open = step.Json.GetProperty("battle").GetString();
                        planned = false;
                        beats = 0;
                        break;
                    case "end":
                        Assert.Equal(open, step.Json.GetProperty("battle").GetString());
                        Assert.True(beats > 0, $"{name}: a battle that ended without a beat");
                        open = null;
                        break;
                    case "gather":
                    case "turn":
                        Assert.Null(open);
                        break;
                    case "beat":
                        Assert.Equal(open, step.Json.GetProperty("battle").GetString());
                        beats += 1;
                        Assert.Equal(beats, step.Json.GetProperty("beat").GetInt32());
                        break;
                    case "consult" when step.Json.TryGetProperty("source", out _):
                        Assert.Equal(open, battle);
                        planned = true;
                        break;
                    case "consult" or "talk":
                        // A strategic step of the new turn, or a talk inside the battle.
                        Assert.Equal(open, battle);
                        if (step.Kind == "consult")
                        {
                            Assert.False(planned && open is not null && beats == 0, $"{name}: a strategic consultation after the battle's planning began");
                        }

                        break;
                    default:
                        break;
                }

                previous = step.Kind;
            }

            Assert.Null(open);
        }
    }

    /// <summary>Each strategic consultation of a turn with an open battle sits between the start and the first battle talk.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the files hold the strategic consultations of the turn that a battle opened, because the rebuild compares them.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 62 strategic consultations in all, 42 of them inside an open battle, and 95 consultations of battle parties.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void StrategicConsultationsRunInsideOpenBattles()
    {
        ImmutableArray<ExportedAiStep> consults = [.. AllSteps().Where(step => step.Kind == "consult")];
        ImmutableArray<ExportedAiStep> strategic = [.. consults.Where(step => !step.Json.TryGetProperty("source", out _))];

        Assert.Equal(62, strategic.Length);
        Assert.Equal(42, strategic.Count(step => step.Json.GetProperty("battle").ValueKind == JsonValueKind.String));
        Assert.Equal(95, consults.Length - strategic.Length);
    }

    /// <summary>Searches every line and row for a key or a machine path.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps secrets and personal paths out of the committed export.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No line, row or step holds <c>sk-or-</c>, <c>openrouter_api_key</c>, a drive path, <c>/Users/</c> or <c>AppData</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoFileHoldsASecretOrAPath()
    {
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleMatch.Match(name);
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

        foreach (ExportedAiStep step in AllSteps().Where(step => step.Kind is "consult" or "talk"))
        {
            JsonElement request = step.Kind == "consult" ? step.Json.GetProperty("request") : default;
            if (request.ValueKind != JsonValueKind.Undefined)
            {
                Assert.DoesNotContain("sk-or-", ExportedBattleMatch.Text(request), StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
