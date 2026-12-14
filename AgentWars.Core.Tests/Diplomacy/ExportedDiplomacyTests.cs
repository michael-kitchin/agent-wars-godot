using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Tests that the messages, stances, agreements and options of the reference's exported matches are read, stored and changed as the reference did.</summary>
/// <remarks>
/// <para>Purpose: Proves the state, the match file, the option changes and the rules for a human's drafts against the four matches of <c>reference/talk-rules</c>.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: No difference in any table, and every refusal and count as the reference gave it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedDiplomacyTests
{
    /// <summary>A seat that no match has, for the recipients that the reference named but never seated.</summary>
    /// <remarks>
    /// <para>Purpose: The export writes to <c>opponent9</c>, which no match has.</para>
    /// <para>When to use: By <see cref="SeatNamed"/>.</para>
    /// <para>Expected outcome: The sixth seat, which no exported match has.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Nobody = new(6);

    /// <summary>The state after every step of the four matches is built from its tables and equals them.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the builder and the comparison for the six diplomacy tables before any rule depends on them.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No difference in any table, for every step, and at least 200 steps checked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedStateBuildsAndEqualsItsTables()
    {
        List<string> differences = [];
        int checkedSteps = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach ((ExportedAiStep step, int index) in match.Steps.Select((step, index) => (step, index)))
            {
                MatchState state = AiStates.Build(map, start, names, step.After);
                differences.AddRange(AiComparison.Differences($"{name} step {index} ({step.Kind})", map, state, names, step.After, AiDiplomacyStates.Tables));
                checkedSteps++;
            }
        }

        Assert.True(checkedSteps >= 200, $"Only {checkedSteps} steps were checked.");
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(5)));
    }

    /// <summary>The state of a step survives the match file whenever its talk differs from the step before.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that what the reference had stored is read back unchanged from the port's own file, with every distinct combination of messages, drafts, stances, agreements, options and limit notes of the four matches.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No difference after the round trip, and more than 20 distinct states written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryDistinctExportedStateSurvivesTheMatchFile()
    {
        List<string> differences = [];
        int written = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            string? previous = null;
            foreach ((ExportedAiStep step, int index) in match.Steps.Select((step, index) => (step, index)))
            {
                MatchState state = AiStates.Build(map, start, names, step.After);
                string signature = string.Join('\n', AiDiplomacyStates.Tables.SelectMany(table => AiDiplomacyStates.Rows(table, map, state, names, step.After).Expected));
                if (signature == previous && index != match.Steps.Length - 1)
                {
                    continue;
                }

                previous = signature;
                MatchState read = StoredStates.RoundTrip(map, state);
                differences.AddRange(AiComparison.Differences($"{name} step {index} ({step.Kind}) after the file", map, read, names, step.After, AiDiplomacyStates.Tables));
                written++;
            }
        }

        Assert.True(written > 20, $"Only {written} states were written.");
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(5)));
    }

    /// <summary>The seven option steps end in the tables that the reference stored.</summary>
    /// <remarks>
    /// <para>Purpose: Replays each change of the AI messages and agreement allowances with <see cref="DiplomacyOptionChange"/>, including the agreements that the game ends because the match no longer allows them.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Seven steps, with the agreements, options and limit notes of the export after each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSevenOptionStepsEndInTheExportedTables()
    {
        List<string> differences = [];
        int replayed = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach ((ExportedAiStep step, int index) in match.Steps.Select((step, index) => (step, index)).Where(pair => pair.step.Kind == "options"))
            {
                MatchState before = AiStates.Build(map, start, names, step.Before);
                MatchState after = DiplomacyOptionChange.Apply(before, ChoiceOf(before.Settings.Diplomacy, step.Json.GetProperty("change")));
                differences.AddRange(AiComparison.Differences($"{name} step {index} (options)", map, after, names, step.After, AiDiplomacyStates.Tables));
                replayed++;
            }
        }

        Assert.Equal(7, replayed);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(5)));
    }

    /// <summary>The fifteen draft steps and fifteen send steps end in the tables that the reference stored, with its refusals.</summary>
    /// <remarks>
    /// <para>Purpose: Replays each stage and cancel with <see cref="HumanDrafts"/> and each send, and counts what the reference counted: 28 drafts kept, 19 refused as a side that is gone, 2 refused as empty, 9 cancelled and 13 messages sent.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Every result and every count as exported, and the messages and drafts of the export after each step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFifteenDraftStepsAndFifteenSendStepsEndInTheExportedTables()
    {
        List<string> differences = [];
        int kept = 0, gone = 0, empty = 0, cancelled = 0, sent = 0, drafts = 0, sends = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach ((ExportedAiStep step, int index) in match.Steps.Select((step, index) => (step, index)).Where(pair => pair.step.Kind is "drafts" or "send"))
            {
                string label = $"{name} step {index} ({step.Kind})";
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId sender = SeatNamed(state, names, step.Json.GetProperty("seat").GetString() ?? string.Empty);
                if (step.Kind == "send")
                {
                    (state, ImmutableArray<SideMessage> messages) = HumanDrafts.Send(state, true, sender);
                    Assert.True(step.Json.GetProperty("sent").GetInt32() == messages.Length, $"{label}: the reference sent {step.Json.GetProperty("sent").GetInt32()} and the port {messages.Length}.");
                    sent += messages.Length;
                    sends++;
                }
                else
                {
                    drafts++;
                    foreach (JsonElement action in step.Json.GetProperty("actions").EnumerateArray())
                    {
                        SeatId to = SeatNamed(state, names, action.GetProperty("to").GetString() ?? string.Empty);
                        if (action.GetProperty("action").GetString() == "cancel")
                        {
                            state = HumanDrafts.Cancel(state, sender, to);
                            cancelled++;
                            continue;
                        }

                        DraftResult result = HumanDrafts.Stage(state, true, sender, to, action.GetProperty("text").GetString() ?? string.Empty);
                        JsonElement wanted = action.GetProperty("result");
                        Assert.True(wanted.GetProperty("success").GetBoolean() == result.IsKept, $"{label}: the result of a draft differs.");
                        if (result.IsKept)
                        {
                            kept++;
                        }
                        else
                        {
                            Assert.Equal(wanted.GetProperty("reason").GetString(), result.Refusal);
                            gone += result.Refusal == HumanDrafts.RecipientGone ? 1 : 0;
                            empty += result.Refusal == HumanDrafts.Empty ? 1 : 0;
                        }

                        state = result.State;
                    }
                }

                differences.AddRange(AiComparison.Differences(label, map, state, names, step.After, ["messages", "drafts"]));
            }
        }

        Assert.Equal((15, 15), (drafts, sends));
        Assert.Equal((28, 19, 2, 9, 13), (kept, gone, empty, cancelled, sent));
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(5)));
    }

    /// <summary>Gives the seat of an exported name, or a seat that no match has.</summary>
    /// <remarks>
    /// <para>Purpose: The export names seats human, opponent and so on, and writes to one that was never seated.</para>
    /// <para>When to use: For every seat column of a draft step.</para>
    /// <para>Expected outcome: The seat in the place of the name, or <see cref="Nobody"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="name">The exported name.</param>
    private static SeatId SeatNamed(MatchState state, string[] names, string name)
    {
        int index = Array.IndexOf(names, name);
        return index >= 0 ? state.Seats[index].Id : Nobody;
    }

    /// <summary>Reads the change of an option step.</summary>
    /// <remarks>
    /// <para>Purpose: A step names the AI messages setting, the allowances, or both, and leaves the rest as it was.</para>
    /// <para>When to use: By the replay of the option steps.</para>
    /// <para>Expected outcome: The choice with the named values replaced.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an allowance or a kind that is not known.</para>
    /// </remarks>
    /// <param name="current">The options before the step.</param>
    /// <param name="change">The step's <c>change</c> object.</param>
    private static DiplomacyChoice ChoiceOf(DiplomacySettings current, JsonElement change)
    {
        AgreementOptions options = current.Agreements;
        if (change.TryGetProperty("allowances", out JsonElement allowances))
        {
            foreach (JsonProperty entry in allowances.EnumerateObject())
            {
                options = options.With(
                    AgreementNames.TryParseKind(entry.Name) ?? throw new InvalidDataException($"Unknown kind {entry.Name}."),
                    AgreementNames.TryParseAllowance(entry.Value.GetString()) ?? throw new InvalidDataException("Unknown allowance."));
            }
        }

        return new DiplomacyChoice(change.TryGetProperty("aiMessages", out JsonElement messages) ? messages.GetBoolean() : current.AiMessages, options);
    }
}
