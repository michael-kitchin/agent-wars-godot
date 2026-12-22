using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests that every exported beat between two AI sides ends as the reference's did.</summary>
/// <remarks>
/// <para>Purpose: Runs each exported beat of two parties from its state and raw drafts, and compares the dice, the draws, the sub-units after, the marches, the activity, the quiet streak and the end reason.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedAiOnlyBeatTests
{
    /// <summary>Every beat of two parties equals the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryBeatOfTwoPartiesEndsAsTheReferenceDid()
    {
        int compared = 0;
        List<string> differences = [];
        List<string> changes = [];
        foreach (GoldenCase beat in ExportedBattles.Beats())
        {
            JsonElement answer = beat.Answer;
            JsonElement exported = answer.GetProperty("battle");
            if (exported.GetProperty("leadPartyId").ValueKind == JsonValueKind.Null)
            {
                continue;
            }

            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(exported, opening, names), state, exported, map);
            JsonElement limit = beat.Args[0].GetProperty("beatLimit");
            battle = battle with { QuietBeatStreak = exported.GetProperty("quietBeatStreak").ValueKind == JsonValueKind.Null ? null : exported.GetProperty("quietBeatStreak").GetInt32() };
            state = state with { Settings = state.Settings with { Battles = state.Settings.Battles with { BeatLimit = limit.ValueKind == JsonValueKind.Null ? null : limit.GetInt32() } } };
            state = ExportedBeatTests.WithStanding(state with { Seed = (uint)beat.Number(1), Battle = battle }, before, opening, names);
            JsonElement orders = answer.GetProperty("orders");
            List<(SeatId Seat, BeatOrders Orders)> plans =
            [
                (battle.Parties.Lead.Seat ?? throw new InvalidDataException("No lead seat"), ExportedBeatOrders.AsElectronUsed(battle.Id.ToString(), answer, "lead", changes)),
                (battle.Parties.Opposing.Seat ?? throw new InvalidDataException("No opposing seat"), ExportedBeatOrders.AsElectronUsed(battle.Id.ToString(), answer, "opposing", changes)),
            ];
            var random = new RememberingRandomSources(new SeededRandomSources());
            BeatAttempt attempt = BattleBeat.Resolve(map, state, plans, random);
            compared++;
            if (attempt.Result is not { } result)
            {
                differences.Add($"{battle.Id}: refused '{attempt.Failure}'");
                continue;
            }

            string NameOf(Owner owner) => owner == Owner.Neutral ? "neutral" : names.First(name => CombatStates.OwnerOf(opening, names, name) == owner);
            string[][] expected = [.. answer.GetProperty("dice").EnumerateArray().Select(list => list.EnumerateArray().Select(ExportedBeatPhaseTests.Text).ToArray())];
            string[][] actual =
            [
                [.. result.Fire.AirDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))],
                [.. result.Fire.RangedDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))],
                [.. result.Melee.Dice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))],
            ];
            for (int stage = 0; stage < 3; stage++)
            {
                if (!expected[stage].SequenceEqual(actual[stage]))
                {
                    differences.Add($"{battle.Id} dice {stage}: expected {expected[stage].Length}, got {actual[stage].Length}");
                }
            }

            double[] drawn = [.. answer.GetProperty("draws").EnumerateArray().Where(stream => stream.GetProperty("purpose").GetString() == "combat").SelectMany(stream => stream.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble()))];
            if (!drawn.SequenceEqual(random.Drawn(RandomPurpose.Combat)))
            {
                differences.Add($"{battle.Id} combat draws differ");
            }

            string[] want = [.. answer.GetProperty("after").GetProperty("battle").GetProperty("subUnits").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[4].GetString()}").Order(StringComparer.Ordinal)];
            string[] got = [.. result.Battle.SubUnits.Select(unit => $"{unit.Id}|{unit.Cell}").Order(StringComparer.Ordinal)];
            if (!want.SequenceEqual(got))
            {
                differences.Add($"{battle.Id} sub-units after differ");
            }

            BeatPlayback playback = BeatPlayback.Build(BattleContext.Of(map, state, battle), attempt);
            string[] wantMoves = [.. answer.GetProperty("moves").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}>{row[2].GetString()}")];
            string[] gotMoves = [.. playback.LeadMoves.Concat(playback.OpposingMoves).Select(march => $"{march.Unit}|{march.From}>{march.To}")];
            if (!wantMoves.Order(StringComparer.Ordinal).SequenceEqual(gotMoves.Order(StringComparer.Ordinal)))
            {
                differences.Add($"{battle.Id} moves differ");
            }

            JsonElement activity = answer.GetProperty("activity");
            BeatActivity? have = result.Battle.LastBeatActivity;
            if (have is not { } found || found.BeatNumber != activity.GetProperty("beatNumber").GetInt32() || found.LeadShots != activity.GetProperty("leadShots").GetInt32()
                || found.OpposingShots != activity.GetProperty("opposingShots").GetInt32() || found.MeleeFought != activity.GetProperty("meleeFought").GetBoolean())
            {
                differences.Add($"{battle.Id} activity differs");
            }

            if (result.Battle.QuietBeatStreak != answer.GetProperty("quietStreak").GetInt32())
            {
                differences.Add($"{battle.Id} quiet streak differs");
            }

            string? endReason = answer.GetProperty("endReason").GetString();
            string? haveReason = result.Battle.EndReason switch
            {
                null => null,
                BattleEndReason.Elimination => "elimination",
                BattleEndReason.Mutual => "mutual",
                BattleEndReason.Quiet => "quiet",
                BattleEndReason.Exit => "exit",
                BattleEndReason.BeatLimit => "beat_limit",
                BattleEndReason other => other.ToString(),
            };
            if (endReason != haveReason)
            {
                differences.Add($"{battle.Id} end reason: wanted {endReason}, got {haveReason}");
            }
        }

        Assert.Equal(27, compared);
        Assert.Equal(ExportedBeatOrders.DropsLostByElectron.AsEnumerable(), changes.Order(StringComparer.Ordinal));
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} beats differ. First: {string.Join(" | ", differences.Take(8))}");
    }
}
