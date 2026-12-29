using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Battles.Briefing;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Compares every prompt of the matches with battles with the reference's, character by character.</summary>
/// <remarks>
/// <para>Purpose: A consultation or a talk that happens while a battle is open, and a battle's own consultations, read a state that the matches without battles never reach. Each prompt is built from the state before its step and compared as it is, with nothing normalized.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: 62 strategic prompts, 95 battle prompts and 154 talk prompts, and no difference.</para>
/// <para>Exceptions: An assertion failure.</para>
/// </remarks>
public sealed class BattleMatchPromptTests
{
    /// <summary>One exported match with its map, opening state and side names.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the parameters of the comparison functions within the limit.</para>
    /// <para>When to use: By the comparison functions of this class.</para>
    /// <para>Expected outcome: A value that deconstructs into its five parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Name">The match name.</param>
    /// <param name="Match">The exported match.</param>
    /// <param name="Map">The loaded map.</param>
    /// <param name="Start">The opening state.</param>
    /// <param name="Names">The seat names in seat order.</param>
    private sealed record PromptCase(string Name, ExportedAiMatch Match, GameMap Map, MatchState Start, string[] Names);

    /// <summary>The strategic consultations, whether a battle is open or not.</summary>
    /// <remarks>
    /// <para>Purpose: Builds each strategic prompt from the state before it, including the three consultations of seats that were not asked.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Sixty-two prompts and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryStrategicPromptIsTheReferences()
    {
        List<string> skipped = [];
        (int count, List<string> differences) = Run(step => !step.Json.TryGetProperty("beat", out _), "consult", (prompt, step) => Strategic(prompt, step, null, skipped));
        Assert.Equal(62, count);
        Assert.Equal(3, skipped.Count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First:\n" + string.Join("\n=====\n", differences.Take(3)));
    }

    /// <summary>The battle consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Builds each battle prompt, the planning and the after-beat ones, from the battle that was open before it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Ninety-five prompts and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryBattlePromptIsTheReferences()
    {
        (int count, List<string> differences) = Run(step => step.Json.TryGetProperty("beat", out _), "consult", Battle);
        Assert.Equal(95, count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First:\n" + string.Join("\n=====\n", differences.Take(3)));
    }

    /// <summary>The talks.</summary>
    /// <remarks>
    /// <para>Purpose: Builds each side's talk prompt and its list of addressable sides, with a battle open or not.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A hundred and fifty-four prompts, which differ only where the corrected rule lets an AI party address the human it fights.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryTalkPromptIsTheReferences()
    {
        int compared = 0;
        (int count, List<string> differences) = Run(_ => true, "talk", (prompt, step) => Talk(prompt, step, () => compared++));
        Assert.Equal(154, count);
        Assert.Equal(147, compared);
        NamedDifferences.Check(differences, CorrectedHumanTalk);
    }

    /// <summary>A prompt built for another side is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the comparison can fail: the first strategic prompt is built for the next seat, and its text must differ.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference for the right seat, and at least one for the other.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void APromptOfAnotherSeatIsReported()
    {
        string name = ExportedBattleMatch.MatchNames[0];
        ExportedAiMatch match = ExportedBattleMatch.Match(name);
        (GameMap map, MatchState start) = BattleMatchStateTests.Open(match);
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = match.Steps.First(candidate => candidate.Kind == "consult" && !candidate.Json.TryGetProperty("beat", out _));
        Assert.Empty(Strategic(new PromptCase(name, match, map, start, names), step, null, []));
        string seat = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        Assert.NotEmpty(Strategic(new PromptCase(name, match, map, start, names), step, names.First(other => other != seat && other != "neutral"), []));
    }

    // Known Mismatches in doc/parity-gate.md: the campaign options table lists the city cells of a hex the seat has not explored as the map printed them, by the damage-under-fog rule the user accepted (doc/combat-rules-v4.md), while the reference reads the true count. Each entry is one table row of one prompt.
    private const string KnownWithMoreRows = "battle-match/campaign turn 4 opponent";

    /// <summary>Gives the line numbers of the rows of the Operation Options table.</summary>
    /// <remarks>
    /// <para>Purpose: In the consultations whose option rows differ on purpose, the rows are the only lines that may differ besides the known ones.</para>
    /// <para>When to use: By the strategic prompt comparison, on the port's message.</para>
    /// <para>Expected outcome: The one-based line numbers as text, empty when the message has no such table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The port's third message.</param>
    private static HashSet<string> OptionRowLines(string message)
    {
        string[] lines = message.Split('\n');
        int heading = Array.IndexOf(lines, OptionRowDifferences.Heading);
        if (heading < 0)
        {
            return [];
        }

        int first = Array.FindIndex(lines, heading + 1, line => line.StartsWith('|'));
        HashSet<string> rows = [];
        for (int line = first + 2; first >= 0 && line < lines.Length && lines[line].StartsWith('|'); line++)
        {
            rows.Add((line + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return rows;
    }

    private static readonly HashSet<string> KnownLines =
    [
        "battle-match/campaign turn 3 opponent message 2 line 96",
        "battle-match/campaign turn 4 opponent message 2 line 99",
        "battle-match/campaign turn 8 opponent message 2 line 138",
    ];

    private static (int Count, List<string> Differences) Run(Func<ExportedAiStep, bool> include, string kind, Func<PromptCase, ExportedAiStep, List<string>> check)
    {
        int count = 0;
        List<string> differences = [];
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleMatch.Match(name);
            (GameMap map, MatchState start) = BattleMatchStateTests.Open(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == kind && include(candidate)))
            {
                count += kind == "talk" ? step.Json.GetProperty("spoken").GetArrayLength() : 1;
                differences.AddRange(check(new PromptCase(name, match, map, start, names), step));
            }
        }

        return (count, differences);
    }

    private static List<string> Strategic(PromptCase prompt, ExportedAiStep step, string? asSeat, List<string> skipped)
    {
        (string name, ExportedAiMatch match, GameMap map, MatchState start, string[] names) = prompt;
        string seatName = asSeat ?? step.Json.GetProperty("seat").GetString() ?? string.Empty;
        string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
        MatchState state = BattleMatchStates.Build(map, start, match, step.Before);
        SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
        string expectedSystem = ExportedBattleMatch.Text(step.Json.GetProperty("prompt")[0][1]);
        ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(expectedSystem));
        int messages = step.Json.GetProperty("prompt").GetArrayLength();
        ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
        var settings = new ConsultSettings { EnabledGroups = groups, UsePrecomputation = step.Json.GetProperty("usePrecomputation").GetBoolean(), StructuredOutputs = !expectedSystem.Contains("Submit your final JSON only", StringComparison.Ordinal), JoinSituation = messages == 2, ToolCalling = ExportedPromptFacts.ListedTools(expectedSystem).Length > 0, Messages = true };
        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat);
        ConsultMessages got = ConsultPrompt.Build(workspace, settings);
        List<string> mine = [got.System, .. got.Users];
        if (mine.Count != messages)
        {
            return [$"{where}: {mine.Count} messages, wanted {messages}"];
        }

        List<string> found = [];
        for (int position = 0; position < messages; position++)
        {
            string wanted = ElectronPrompt.Message(where, position, ExportedBattleMatch.Text(step.Json.GetProperty("prompt")[position][1]));
            List<string> lines = DifferingLines(wanted, mine[position]);
            foreach (string line in lines.Where(line => KnownLines.Contains($"{where} message {position} line {line}")).ToList())
            {
                skipped.Add(line);
                lines.Remove(line);
            }

            if (position == 2 && (OptionRowDifferences.Applies(where) || where == KnownWithMoreRows))
            {
                HashSet<string> rowLines = OptionRowLines(mine[position]);
                int before = lines.Count;
                lines.RemoveAll(rowLines.Contains);
                int removed = before - lines.Count;
                if (removed != (where == KnownWithMoreRows ? 2 : removed) || removed == 0)
                {
                    lines.Add($"{where}: {removed} Operation Options rows differ, where at least one (two for the known case) must");
                }
            }

            if (lines.Count > 0)
            {
                found.Add($"{where} message {position}: {(TextDifference.First(wanted, mine[position]) ?? "none")} | lines {string.Join(",", lines)}");
            }
        }

        return found;
    }

    private static List<string> Battle(PromptCase prompt, ExportedAiStep step)
    {
        (string name, ExportedAiMatch match, GameMap map, MatchState start, string[] names) = prompt;
        MatchState state = BattleMatchStates.Build(map, start, match, step.Before);
        Battle battle = state.Battle ?? throw new InvalidDataException($"{name}: no open battle before a battle consultation.");
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
        var workspace = new ConsultWorkspace(map, state, seat);
        JsonElement recorded = step.Json.GetProperty("prompt");
        // Some sentences changed on purpose, so the reference's texts are translated before they are compared.
        string wantedSystem = CorrectedPrompt.Translate(ExportedBattleMatch.Text(recorded[0][1]));
        ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
        bool tools = !step.Json.TryGetProperty("parameters", out JsonElement parameters) || parameters.ValueKind != JsonValueKind.Array || parameters.EnumerateArray().Any(item => item.GetString() == "tools");
        var settings = new ConsultSettings { EnabledGroups = groups, UsePrecomputation = false, StructuredOutputs = !wantedSystem.Contains("Submit your final JSON only", StringComparison.Ordinal), JoinSituation = recorded.GetArrayLength() == 2, ToolCalling = tools, Messages = true, Battle = new BattleConsultInput([.. ExportedBattleBriefingTests.NotesOf(step, seatName, battle, state, names)]) };
        ConsultMessages mine = BattleConsultPrompt.Build(workspace, settings);
        string label = $"{name} {seatName} beat {battle.Beat}";
        List<string> found = [];
        if (!string.Equals(mine.System, wantedSystem, StringComparison.Ordinal))
        {
            found.Add($"{label} system: {(TextDifference.First(wantedSystem, mine.System) ?? "none")}");
        }

        string[] wantedUsers = [.. recorded.EnumerateArray().Skip(1).Select(entry => CorrectedPrompt.Translate(ExportedBattleMatch.Text(entry[1])))];
        if (wantedUsers.Length != mine.Users.Length)
        {
            found.Add($"{label}: {mine.Users.Length} user messages, wanted {wantedUsers.Length}");
            return found;
        }

        for (int index = 0; index < wantedUsers.Length; index++)
        {
            if (!string.Equals(mine.Users[index], wantedUsers[index], StringComparison.Ordinal))
            {
                found.Add($"{label} user {index}: {(TextDifference.First(wantedUsers[index], mine.Users[index]) ?? "none")}");
            }
        }

        return found;
    }

    private static List<string> Talk(PromptCase promptCase, ExportedAiStep step, Action promptCompared)
    {
        (string name, ExportedAiMatch match, GameMap map, MatchState start, string[] names) = promptCase;
        MatchState state = BattleMatchStates.Build(map, start, match, step.Before);
        List<string> found = [];
        foreach (JsonElement spoken in step.Json.GetProperty("spoken").EnumerateArray())
        {
            string seatName = spoken.GetProperty("seat").GetString() ?? string.Empty;
            string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
            SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
            bool inBattle = spoken.GetProperty("battle").ValueKind == JsonValueKind.String;
            Battle? battle = state.Battle;
            TalkPromptRead read = inBattle
                ? BattleTalkPromptReader.Read(map, state, seat, ExportedBattleBriefingTests.NotesOf(step, seatName, battle ?? throw new InvalidDataException($"{where}: no open battle for a battle talk."), state, names))
                : TalkPromptReader.Read(map, state, seat);
            string[] wanted = [.. spoken.GetProperty("addressable").EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
            string[] got = [.. read.Addressable.Select(id => names[state.Seats.ToList().FindIndex(candidate => candidate.Id == id)])];
            if (!wanted.SequenceEqual(got, StringComparer.Ordinal))
            {
                found.Add($"{where}: sides {string.Join(",", got)}, wanted {string.Join(",", wanted)}");
            }

            // Seven talks have no prompt: the side had nobody to write to or no turn of its own left, and the reference built none.
            if (!spoken.TryGetProperty("prompt", out JsonElement prompt))
            {
                continue;
            }

            promptCompared();
            Compare(found, where + " system", ExportedBattleMatch.Text(prompt[0][1]), TalkSystemText.Build(read.Input));
            Compare(found, where + " situation", ExportedBattleMatch.Text(prompt[1][1]), TalkPromptText.Situation(read.Input));
        }

        return found;
    }

    private static void Compare(List<string> found, string label, string wanted, string got)
    {
        if (string.Equals(wanted, got, StringComparison.Ordinal))
        {
            return;
        }

        int at = 0;
        while (at < got.Length && at < wanted.Length && got[at] == wanted[at])
        {
            at++;
        }

        found.Add($"{label}: differs at {at}, got ...{got[Math.Max(0, at - 50)..Math.Min(got.Length, at + 90)]} wanted ...{wanted[Math.Max(0, at - 50)..Math.Min(wanted.Length, at + 90)]}");
    }

    private static List<string> DifferingLines(string wanted, string got)
    {
        string[] left = wanted.Split('\n');
        string[] right = got.Split('\n');
        List<string> lines = [];
        for (int line = 0; line < Math.Max(left.Length, right.Length); line++)
        {
            string a = line < left.Length ? left[line] : "<end>";
            string b = line < right.Length ? right[line] : "<end>";
            if (!string.Equals(a, b, StringComparison.Ordinal))
            {
                lines.Add($"{line + 1}");
            }
        }

        return lines;
    }

    /// <summary>The differences of the corrected rule: in a battle against a human the reference's AI party had no one to write to, and the port's writes to the human.</summary>
    private static readonly NamedDifference[] CorrectedHumanTalk =
    [
                                                            new("An AI party writes to the human it fights", "battle-match/player turn 3 opponent: sides human, wanted "),
            new("An AI party writes to the human it fights", "battle-match/player turn 3 opponent: sides human, wanted "),
            new("An AI party writes to the human it fights", "battle-match/player turn 3 opponent: sides human, wanted "),
new("An AI party writes to the human it fights", "battle-match/player turn 5 opponent: sides human, wanted "),
new("An AI party writes to the human it fights", "battle-match/player turn 5 opponent: sides human, wanted "),
new("An AI party writes to the human it fights", "battle-match/player turn 5 opponent: sides human, wanted "),
new("An AI party writes to the human it fights", "battle-match/player turn 5 opponent: sides human, wanted "),
        ];
}
