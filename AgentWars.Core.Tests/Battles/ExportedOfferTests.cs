using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Plays the reference's paused turns again and compares the offers, the draws and the state after.</summary>
/// <remarks>
/// <para>Purpose: Proves the pause before melee, the probes, the AI-only choice and the resumed turn against the reference's own exported cases.</para>
/// <para>When to use: Part of the targeted checks of the battle rules.</para>
/// <para>Expected outcome: Every exported case matches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedOfferTests
{
    [Fact]
    public void EveryExportedOfferAndResumedTurnEqualsThePorts()
    {
        List<string> differences = [];
        int compared = 0;
        int paused = 0;
        int fought = 0;
        foreach (GoldenCase golden in ExportedBattles.Offers())
        {
            string? difference = Play(golden, out bool wasPaused, out bool didFight);
            compared++;
            paused += wasPaused ? 1 : 0;
            fought += didFight ? 1 : 0;
            if (difference is not null)
            {
                differences.Add($"case {compared - 1}: {difference}");
            }
        }

        Assert.Equal(48, compared);
        Assert.True(paused >= 25, "Too few paused turns: " + paused);
        Assert.True(fought >= 8, "Too few fights: " + fought);
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} differ. First: {string.Join(" | ", differences.Take(3))}");
    }

    private static string? Play(GoldenCase golden, out bool wasPaused, out bool didFight)
    {
        wasPaused = false;
        didFight = false;
        JsonElement match = golden.Args[0];
        JsonElement answer = golden.Answer;
        (GameMap map, MatchState opening) = CombatStates.Start(match, (uint)golden.Number(1), GameSize.Small, match.GetProperty("fog").GetBoolean());
        JsonElement before = answer.GetProperty("before");
        string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(seat => seat[0].GetString() ?? string.Empty)];
        MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32()) with
        {
            PreviousHexes = before.GetProperty("previousHexes").EnumerateArray().ToImmutableSortedDictionary(row => CombatStates.Id(row[0]), row => HexCell.Parse(row[1].GetString() ?? string.Empty)),
        };
        Dictionary<SeatId, OrderSet> orders = answer.GetProperty("orders").EnumerateArray()
            .ToDictionary(row => CombatStates.OwnerOf(state, names, row[0].GetString()).Seat ?? default, row => RecordedOrderSets.SetOf(row[1]));
        var random = new RememberingRandomSources(new SeededRandomSources());
        var settings = new BattleSettings(Enum.Parse<AiOnlyBattles>(match.GetProperty("aiOnly").GetString() ?? "none", true), null, HumanBattles.HumanAgainstAi);

        PausedTurn pause = StrategicTurn.ResolveToMelee(state, map, orders, random, ImmutableHashSet<SeatId>.Empty);
        BattleOfferSet offers = BattleOffers.For(map, pause, settings, random);
        int firstStreams = random.Streams.Count;
        wasPaused = offers.Pauses;
        bool awaiting = answer.GetProperty("awaiting").GetBoolean();
        if (awaiting != offers.Pauses)
        {
            return $"awaiting {offers.Pauses} but expected {awaiting}";
        }

        // A turn that did not pause reports no candidates, so there is nothing to compare.
        if (awaiting && CandidatesDifference(answer, state, names, offers) is { } candidates)
        {
            return candidates;
        }

        HexCell? chosen = answer.GetProperty("autoStart").ValueKind == JsonValueKind.String ? HexCell.Parse(answer.GetProperty("autoStart").GetString() ?? string.Empty) : null;
        didFight = chosen is not null;
        TurnResult result = StrategicTurn.Finish(pause, chosen is { } hex ? new HashSet<HexCell> { hex } : [], random);
        return DrawsDifference(answer, random, awaiting, firstStreams) ?? AfterDifference(answer.GetProperty("after"), result.State, names);
    }

    private static string? CandidatesDifference(JsonElement answer, MatchState state, string[] names, BattleOfferSet offers)
    {
        string[] wanted = [.. answer.GetProperty("candidates").EnumerateArray().Select(row => RowText(row[0].GetString() ?? string.Empty, row[1].EnumerateArray().Select(party => $"{party[0].GetString()}:{party[1].GetString()}"), row[2].GetInt32() == 1))];
        OfferRow[] rows = offers.AiOnly is { } aiOnly ? [.. aiOnly.Rows] : [.. offers.Seats.SelectMany(seat => seat.Rows)];
        string[] got = [.. rows.Select(row => RowText(row.Candidate.Cell.ToString(), row.Candidate.Parties.Select(party => $"{MatchSnapshots.NameOf(state, names, party.Owner)}:{party.Summary}"), row.Eligible))];
        if (!wanted.SequenceEqual(got, StringComparer.Ordinal))
        {
            return $"candidates [{string.Join("; ", got)}] but expected [{string.Join("; ", wanted)}]";
        }

        string? chosen = answer.GetProperty("chosen").ValueKind == JsonValueKind.String ? answer.GetProperty("chosen").GetString() : null;
        return chosen == offers.AiOnly?.Chosen?.ToString() ? null : $"AI-only choice {offers.AiOnly?.Chosen} but expected {chosen}";
    }

    private static string RowText(string hex, IEnumerable<string> parties, bool eligible) => $"{hex}|{string.Join(",", parties)}|{(eligible ? 1 : 0)}";

    private static string? DrawsDifference(JsonElement answer, RememberingRandomSources random, bool awaiting, int firstStreams)
    {
        // The reference opens the stream of the mercenary order even when nobody is hired and nothing is drawn from it; the port opens it only when needed.
        string[] wanted = [.. answer.GetProperty("firstDraws").EnumerateArray().Concat(answer.GetProperty("resumeDraws").EnumerateArray()).Where(stream => stream.GetProperty("purpose").GetString() != "mercenaryOrder" || stream.GetProperty("draws").GetArrayLength() > 0).Select(StreamText)];
        List<(RandomSequence Stream, List<double> Values)> streams = [.. random.Streams];
        if (!awaiting)
        {
            // The reference never reopened the combat stream, so the resumed part joins the first one.
            streams[0].Values.AddRange(streams[firstStreams].Values);
            streams.RemoveAt(firstStreams);
        }

        string[] got = [.. streams.Select(row => StreamText(row.Stream, row.Values))];
        for (int index = 0; index < Math.Max(got.Length, wanted.Length); index++)
        {
            string left = index < got.Length ? got[index] : "(none)";
            string right = index < wanted.Length ? wanted[index] : "(none)";
            if (!string.Equals(left, right, StringComparison.Ordinal))
            {
                return $"stream {index} of {got.Length} (expected {wanted.Length}): {left[..Math.Min(70, left.Length)]} but expected {right[..Math.Min(70, right.Length)]}";
            }
        }

        return null;
    }

    private static string StreamText(JsonElement stream) =>
        $"{stream.GetProperty("purpose").GetString()}|{stream.GetProperty("seed").GetUInt32()}|{stream.GetProperty("skippedDraws").GetInt32()}|{string.Join(",", stream.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble().ToString("R", CultureInfo.InvariantCulture)))}";

    private static string StreamText(RandomSequence stream, List<double> values) =>
        $"{char.ToLowerInvariant(stream.Purpose.ToString()[0])}{stream.Purpose.ToString()[1..]}|{stream.Seed}|{stream.SkippedDraws}|{string.Join(",", values.Select(value => value.ToString("R", CultureInfo.InvariantCulture)))}";

    private static string? AfterDifference(JsonElement after, MatchState state, string[] names)
    {
        (string Name, string[] Got, string[] Wanted)[] tables =
        [
            ("units", [.. state.Units.Select(unit => $"{unit.Id}|{MatchSnapshots.NameOf(state, names, unit.Owner)}|{unit.Cell}|{unit.DisplayOrder}|{unit.FormedTurn}|{(unit.IsMercenary ? 1 : 0)}")], Wanted(after, "units", 6)),
            ("control", [.. state.Control.Select(pair => $"{pair.Key}|{MatchSnapshots.NameOf(state, names, pair.Value)}")], Wanted(after, "control", 2)),
            ("credits", [.. state.Seats.Select((seat, index) => $"{names[index]}|{seat.Credits}").Where(row => !row.EndsWith("|0", StringComparison.Ordinal))], [.. Wanted(after, "credits", 2).Where(row => !row.EndsWith("|0", StringComparison.Ordinal))]),
        ];
        foreach ((string name, string[] got, string[] wanted) in tables)
        {
            string[] ordered = [.. got.Order(StringComparer.Ordinal)];
            string[] expected = [.. wanted.Order(StringComparer.Ordinal)];
            for (int index = 0; index < Math.Max(ordered.Length, expected.Length); index++)
            {
                string left = index < ordered.Length ? ordered[index] : "(none)";
                string right = index < expected.Length ? expected[index] : "(none)";
                if (!string.Equals(left, right, StringComparison.Ordinal))
                {
                    return $"{name} row {index}: {left} but expected {right}";
                }
            }
        }

        return state.TurnNumber == after.GetProperty("turn").GetInt32() ? null : $"turn {state.TurnNumber}";
    }

    private static string[] Wanted(JsonElement after, string table, int columns) =>
        [.. after.GetProperty(table).EnumerateArray().Select(row => string.Join('|', row.EnumerateArray().Take(columns).Select(value => value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText())))];
}
