using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Plays every battle of the exported matches with battles from the state before each step and compares it with the reference.</summary>
/// <remarks>
/// <para>Purpose: Proves that the start, each beat and the end of every battle that a match fought end as they did in the reference: the battle, its dice and draws, its stash and baseline, and the tables of the match after it.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: No difference in the 13 starts, 42 beats and 13 ends. The steps that carry a consultation's result (29) are compared by the consultation tests.</para>
/// <para>Exceptions: An assertion failure.</para>
/// </remarks>
public sealed class BattleMatchBattleTests
{
    /// <summary>The state that a chained step starts from, and what receives the state that it leaves.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test play a match on from the port's own states, so a small error shows as it grows.</para>
    /// <para>When to use: Pass one to a start, beat or end comparison, in place of the state that the file's tables describe.</para>
    /// <para>Expected outcome: The comparison runs from <see cref="Before"/> and hands its result to <see cref="Capture"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Before">The state to start from.</param>
    /// <param name="Capture">Receives the state that the step leaves.</param>
    internal sealed record Chained(MatchState Before, Action<MatchState> Capture);

    private static readonly string[] AfterTables = [.. AiComparison.TurnTables, "ai_callbacks", "turn_notes", "ai_losses"];

    /// <summary>The starts.</summary>
    /// <remarks>
    /// <para>Purpose: Places each battle from the state that the turn left, with the previous hexes the port derived, and compares it with the snapshot the reference stored, its stash and its baseline.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Thirteen starts and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryStartPlacesTheBattleAsInTheReference()
    {
        (int compared, List<string> differences) = Each("start", (name, match, index, map, start) => StartDifferences(name, match, index, map, start));
        Assert.Equal(13, compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: {string.Join(" || ", differences.Take(8))}");
    }

    /// <summary>The beats.</summary>
    /// <remarks>
    /// <para>Purpose: Resolves each beat from the battle that was open and the plans of its parties, and compares the dice, the draws, the activity, the end, the battle and the tables after it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Forty-two beats and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryBeatEndsAsInTheReference()
    {
        (int compared, List<string> differences) = Each("beat", (name, match, index, map, start) => BeatDifferences(name, match, index, map, start));
        Assert.Equal(42, compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: {string.Join(" || ", differences.Take(8))}");
    }

    /// <summary>The ends.</summary>
    /// <remarks>
    /// <para>Purpose: Closes each battle in the mode that its end used, and compares the parents it destroyed and the tables after it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Thirteen ends and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryEndClosesTheBattleAsInTheReference()
    {
        (int compared, List<string> differences) = Each("end", (name, match, index, map, start) => EndDifferences(name, match, index, map, start));
        Assert.Equal(13, compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: {string.Join(" || ", differences.Take(8))}");
    }

    /// <summary>A changed sub-unit, battle broadcast or note of the reference is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the battle comparison can fail: the first beat is compared with its own tables, and then with a copy whose battle snapshot holds one sub-unit in another hex.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference for the real tables, and one for the changed snapshot.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedSubUnitIsReported()
    {
        string name = ExportedBattleMatch.MatchNames[0];
        ExportedAiMatch match = ExportedBattleMatch.Match(name);
        (GameMap map, MatchState start) = BattleMatchStateTests.Open(match);
        int index = match.Steps.ToList().FindIndex(step => step.Kind == "beat");
        Assert.Empty(BeatDifferences(name, match, index, map, start));

        string text = BattleMatchStates.Config(match.Steps[index].After, BattleMatchStates.Keys.Snapshot) ?? throw new InvalidOperationException("No snapshot.");
        JsonObject snapshot = JsonNode.Parse(text)?.AsObject() ?? throw new InvalidOperationException("No snapshot.");
        JsonArray units = snapshot["subUnits"]?.AsArray() ?? throw new InvalidOperationException("No sub-units.");
        string other = units[1]?["h3Index"]?.GetValue<string>() ?? string.Empty;
        string own = units[0]?["h3Index"]?.GetValue<string>() ?? string.Empty;
        Assert.NotEqual(own, other);
        units[0]!["h3Index"] = other;
        AiTables changedTables = match.Steps[index].After with
        {
            Rows = match.Steps[index].After.Rows.SetItem("game_config", [.. match.Steps[index].After.Of("game_config").Select(row => AiStates.Text(row, "key") == BattleMatchStates.Keys.Snapshot ? WithValue(row, snapshot.ToJsonString()) : row)]),
        };
        ExportedAiMatch changed = match with { Steps = match.Steps.SetItem(index, match.Steps[index] with { After = changedTables }) };
        Assert.NotEmpty(BeatDifferences(name, changed, index, map, start));
    }

    private static JsonElement WithValue(JsonElement row, string value)
    {
        JsonObject changed = JsonNode.Parse(row.GetRawText())?.AsObject() ?? throw new InvalidOperationException("No row.");
        changed["value"] = value;
        using JsonDocument document = JsonDocument.Parse(changed.ToJsonString());
        return document.RootElement.Clone();
    }

    private static (int Compared, List<string> Differences) Each(string kind, Func<string, ExportedAiMatch, int, GameMap, MatchState, List<string>> check)
    {
        int compared = 0;
        List<string> differences = [];
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleMatch.Match(name);
            (GameMap map, MatchState start) = BattleMatchStateTests.Open(match);
            for (int index = 0; index < match.Steps.Length; index++)
            {
                if (match.Steps[index].Kind == kind)
                {
                    compared++;
                    differences.AddRange(check(name, match, index, map, start with { PreviousHexes = BattleMatchHistory.Of(name).Previous[index] }));
                }
            }
        }

        return (compared, differences);
    }

    internal static List<string> StartDifferences(string name, ExportedAiMatch match, int index, GameMap map, MatchState start, Chained? chain = null)
    {
        ExportedAiStep step = match.Steps[index];
        string label = $"{name} start {step.Json.GetProperty("battle").GetString()}";
        string[] names = AiStates.NamesOf(match);
        MatchState before = chain?.Before ?? BattleMatchStates.Build(map, start, match, step.Before);
        MatchState after = BattleMatchStates.Build(map, start, match, step.After);
        BattleStartResult started = BattleSession.Start(map, before, HexCell.Parse(step.Json.GetProperty("hex").GetString() ?? string.Empty), new SeededRandomSources(), false, new BattleId(step.Json.GetProperty("battle").GetString() ?? string.Empty));
        List<string> found = [];
        if (started.State?.Battle is not { } got || after.Battle is not { } want)
        {
            return [$"{label}: no battle ({started.Refusal})"];
        }

        string? difference = ExportedStartTests.Compare(want, got, true);
        if (difference is not null)
        {
            string detail = difference == "sub-units" ? $" (port only [{string.Join("; ", got.SubUnits.Except(want.SubUnits).Take(2))}], reference only [{string.Join("; ", want.SubUnits.Except(got.SubUnits).Take(2))}])" : string.Empty;
            found.Add($"{label}: the battle differs in its {difference}{detail}");
        }

        string[] gotLines = [.. BattleMatchStates.Lines(started.State.CallbackStash, started.State.TransportBaseline)];
        string[] wantLines = [.. BattleMatchStates.Lines(BattleMatchStates.Stash(start, names, step.After), BattleMatchStates.Baseline(step.After))];
        if (!gotLines.SequenceEqual(wantLines, StringComparer.Ordinal))
        {
            found.Add($"{label}: the stash and baseline differ: port [{string.Join("; ", gotLines)}] reference [{string.Join("; ", wantLines)}]");
        }

        chain?.Capture(started.State);
        found.AddRange(AiComparison.Differences(label, map, started.State, names, step.After, ["ai_callbacks", "units", "cargo"]));
        return found;
    }

    internal static List<string> BeatDifferences(string name, ExportedAiMatch match, int index, GameMap map, MatchState start, Chained? chain = null)
    {
        ExportedAiStep step = match.Steps[index];
        JsonElement json = step.Json;
        string label = $"{name} {json.GetProperty("battle").GetString()} beat {json.GetProperty("beat").GetInt32()}";
        string[] names = AiStates.NamesOf(match);
        var random = new RememberingRandomSources(new SeededRandomSources());
        (MatchState before, BeatAttempt attempt) = PlayBeat(match, index, map, names, (random, chain?.Before ?? BattleMatchStates.Build(map, start, match, match.Steps[index].Before)));
        JsonElement facts = json.GetProperty("facts");
        List<string> found = [];
        if (facts.GetProperty("success").GetBoolean() != (attempt.Result is not null))
        {
            return [$"{label}: the beat {(attempt.Result is null ? "was refused: " + attempt.Failure : "was played")}, the reference {(facts.GetProperty("success").GetBoolean() ? "played it" : "refused it")}"];
        }

        if (attempt.Result is not { } result)
        {
            chain?.Capture(before);
            return found;
        }

        string NameOf(Owner owner) => owner == Owner.Neutral ? "neutral" : names[before.Seats.ToList().FindIndex(seat => seat.Id == owner.Seat)];
        string[][] expected = [.. facts.GetProperty("dice").EnumerateArray().Select(list => list.EnumerateArray().Select(ExportedBeatPhaseTests.Text).ToArray())];
        string[][] actual = [[.. result.Fire.AirDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))], [.. result.Fire.RangedDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))], [.. result.Melee.Dice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))]];
        for (int stage = 0; stage < 3; stage++)
        {
            if (!expected[stage].SequenceEqual(actual[stage], StringComparer.Ordinal))
            {
                found.Add($"{label}: dice of stage {stage}: port [{string.Join("; ", actual[stage].Take(3))}] reference [{string.Join("; ", expected[stage].Take(3))}]");
            }
        }

        string[] gotDraws = [.. random.Streams.Where(row => row.Values.Count > 0).Select(row => $"{char.ToLowerInvariant(row.Stream.Purpose.ToString()[0])}{row.Stream.Purpose.ToString()[1..]}|{row.Stream.Seed}|{string.Join(',', row.Values.Select(value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}")];
        string[] wantDraws = [.. json.GetProperty("draws").EnumerateArray().Where(row => row.GetProperty("draws").GetArrayLength() > 0).Select(row => $"{row.GetProperty("purpose").GetString()}|{row.GetProperty("seed").GetRawText()}|{string.Join(',', row.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}")];
        if (!gotDraws.SequenceEqual(wantDraws, StringComparer.Ordinal))
        {
            found.Add($"{label}: draws: port [{string.Join("; ", gotDraws.Except(wantDraws).Take(2).Select(Short))}] reference [{string.Join("; ", wantDraws.Except(gotDraws).Take(2).Select(Short))}]");
        }

        MatchState after = BattleMatchStates.Build(map, start, match, step.After);
        string? difference = after.Battle is { } want ? ExportedStartTests.Compare(want, result.Battle, true) : "no battle after";
        if (difference is not null)
        {
            found.Add($"{label}: the battle after the beat differs in its {difference}");
        }

        BeatActivity? have = result.Battle.LastBeatActivity;
        JsonElement activity = facts.GetProperty("activity");
        bool sameActivity = activity.ValueKind == JsonValueKind.Object
            ? have is { } own && own.BeatNumber == activity.GetProperty("beatNumber").GetInt32() && own.LeadShots == activity.GetProperty("leadShots").GetInt32() && own.OpposingShots == activity.GetProperty("opposingShots").GetInt32() && own.MeleeFought == activity.GetProperty("meleeFought").GetBoolean()
            : have is null;
        if (!sameActivity)
        {
            found.Add($"{label}: the beat's activity differs");
        }

        JsonElement streak = facts.GetProperty("quietStreak");
        int? wantedStreak = streak.ValueKind == JsonValueKind.Number ? streak.GetInt32() : null;
        if (result.Battle.QuietBeatStreak != wantedStreak)
        {
            found.Add($"{label}: the quiet streak is {result.Battle.QuietBeatStreak?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none"}, the reference {wantedStreak?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none"}");
        }

        string? reason = result.Battle.EndReason switch
        {
            null => null,
            BattleEndReason.BeatLimit => "beat_limit",
            BattleEndReason other => other.ToString().ToLowerInvariant(),
        };
        if (reason != facts.GetProperty("endReason").GetString())
        {
            found.Add($"{label}: the battle ends with {reason ?? "nothing"}, the reference with {facts.GetProperty("endReason").GetString() ?? "nothing"}");
        }

        chain?.Capture(result.State with { Battle = result.Battle });
        found.AddRange(AiComparison.Differences(label, map, result.State, names, step.After, AfterTables));
        return found;
    }

    internal static List<string> EndDifferences(string name, ExportedAiMatch match, int index, GameMap map, MatchState start, Chained? chain = null)
    {
        ExportedAiStep step = match.Steps[index];
        string label = $"{name} {step.Json.GetProperty("battle").GetString()} end";
        string[] names = AiStates.NamesOf(match);
        MatchState before = chain?.Before ?? BattleMatchStates.Build(map, start, match, step.Before);
        string battleId = step.Json.GetProperty("battle").GetString() ?? string.Empty;
        ImmutableArray<DestroyedBattleParent> played = [];
        for (int earlier = 0; earlier < index; earlier++)
        {
            if (match.Steps[earlier].Kind == "beat" && match.Steps[earlier].Json.GetProperty("battle").GetString() == battleId
                && chain is null && PlayBeat(match, earlier, map, names, (new SeededRandomSources(), BattleMatchStates.Build(map, start with { PreviousHexes = BattleMatchHistory.Of(name).Previous[earlier] }, match, match.Steps[earlier].Before))).Attempt.Result is { } beat)
            {
                played = [.. played, .. beat.Battle.DestroyedParents.Where(parent => played.All(known => known.Id != parent.Id))];
            }
        }

        before = chain is null ? before with { Battle = before.Battle is { } open ? open with { DestroyedParents = played } : null } : before;
        BattleEndMode mode = step.Json.GetProperty("mode").GetString() switch
        {
            "human" => BattleEndMode.Human,
            "twoParty" => BattleEndMode.TwoParty,
            _ => BattleEndMode.Plain,
        };
        BattleEnd ended = BattleSession.End(map, before, mode);
        List<string> found = [];
        string NameOf(Owner owner) => owner == Owner.Neutral ? "neutral" : names[before.Seats.ToList().FindIndex(seat => seat.Id == owner.Seat)];
        string[] got = [.. ended.Destroyed.Select(parent => $"{parent.Id}|{NameOf(parent.Owner)}|{parent.Unit.Type.ToString().ToLowerInvariant()}|{parent.DisplayName}|{parent.Unit.Cell}").Order(StringComparer.Ordinal)];
        string[] wanted = [.. step.Json.GetProperty("destroyed").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetString()}|{row[4].GetString()}").Order(StringComparer.Ordinal)];
        if (!got.SequenceEqual(wanted, StringComparer.Ordinal))
        {
            found.Add($"{label}: destroyed parents: port [{string.Join("; ", got.Except(wanted).Take(3))}] reference [{string.Join("; ", wanted.Except(got).Take(3))}]");
        }

        chain?.Capture(ended.State);
        found.AddRange(AiComparison.Differences(label, map, ended.State, names, step.After, AfterTables));
        return found;
    }

    private static (MatchState Before, BeatAttempt Attempt) PlayBeat(ExportedAiMatch match, int index, GameMap map, string[] names, (IRandomSources Random, MatchState Before) given)
    {
        ExportedAiStep step = match.Steps[index];
        JsonElement json = step.Json;
        (IRandomSources random, MatchState before) = given;
        Battle battle = before.Battle ?? throw new InvalidDataException($"No open battle at step {index}.");
        List<(SeatId Seat, BeatOrders Orders)> plans = [.. json.GetProperty("drafts").EnumerateArray().Select(draft => (SeatOf(before, names, draft.GetProperty("seat").GetString()), ExportedBeatOrders.Read(draft.GetProperty("plan"))))];
        if (json.GetProperty("human").ValueKind == JsonValueKind.Object)
        {
            plans.Add((battle.Parties.Lead.Seat ?? throw new InvalidDataException("No human seat."), ExportedBeatOrders.Read(json.GetProperty("human"))));
        }

        return (before, BattleBeat.Resolve(map, before, plans, random));
    }

    private static string Short(string text) => text.Length <= 90 ? text : text[..90];

    private static SeatId SeatOf(MatchState state, string[] names, string? name) =>
        state.Seats[Array.IndexOf(names, name)].Id;
}
