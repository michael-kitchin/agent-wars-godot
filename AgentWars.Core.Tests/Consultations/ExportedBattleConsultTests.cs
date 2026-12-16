using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Decides again whether the reference's commanders were consulted after each beat of the exported battles.</summary>
/// <remarks>
/// <para>Purpose: The export records, for every seat asked after a beat, whether it was consulted and the overrides and subscriptions that fired. The playback is rebuilt from the beat's recorded losses, marches and dice, which hold no killer, so a kill is the one thing that the rebuilt beat cannot show.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every seat that the reference was asked after a beat gets the same overrides, subscriptions and answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleConsultTests
{
    /// <summary>Replays the decision of every recorded after-beat result.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the port with the reference on the beats of the four exported battles.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedAfterBeatDecisionIsTheSame()
    {
        List<string> differences = [];
        int compared = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep after in match.Steps.Where(step => step.Kind == "afterBeat"))
            {
                int beat = after.Json.GetProperty("beat").GetInt32();
                string battle = after.Json.GetProperty("battle").GetString() ?? string.Empty;
                ExportedAiStep? played = match.Steps.FirstOrDefault(step => step.Kind == "beat" && step.Json.GetProperty("battle").GetString() == battle && step.Json.GetProperty("beat").GetInt32() == beat - 1);
                foreach (JsonElement result in after.Json.GetProperty("results").EnumerateArray())
                {
                    string seatName = result.GetProperty("seat").GetString() ?? string.Empty;
                    ExportedAiStep? asked = match.Steps.FirstOrDefault(step => step.Kind == "consult" && step.Json.GetProperty("battle").GetString() == battle
                        && step.Json.GetProperty("beat").GetInt32() == beat && step.Json.GetProperty("seat").GetString() == seatName
                        && step.Json.GetProperty("source").GetString() == "afterBeat");
                    if (played is null || asked is null)
                    {
                        continue;
                    }

                    compared++;
                    differences.AddRange(Differences($"{name} {seatName} beat {beat}", map, start, names, asked, played, result));
                }
            }
        }

        Assert.True(compared >= 6, $"Only {compared} decisions were compared.");
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {compared} decisions:\n{string.Join("\n", differences.Take(25))}");
    }

    /// <summary>Decides one recorded after-beat result again and compares it.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state and the playback of the beat and reads the decision.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: The differences found.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The name of the case.</param>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="asked">The consultation that followed.</param>
    /// <param name="played">The beat that was resolved.</param>
    /// <param name="result">The recorded result.</param>
    private static List<string> Differences(string label, GameMap map, MatchState start, string[] names, ExportedAiStep asked, ExportedAiStep played, JsonElement result)
    {
        MatchState state = AiStates.Build(map, start, names, asked.Before);
        using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(asked.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
        Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
        SeatId seat = state.Seats[Array.IndexOf(names, result.GetProperty("seat").GetString())].Id;
        BattleConsultDecision decision = BattleConsults.Evaluate(state with { Battle = battle }, battle, Playback(state, battle, names, played.Json.GetProperty("facts")), seat, true);
        List<string> found = [];
        string[] wantedOverrides = [.. result.GetProperty("overrides").EnumerateArray().Select(row => row.GetProperty("unitId").GetString() ?? string.Empty)];
        string[] gotOverrides = [.. decision.Overrides.Select(row => row.SubUnit?.ToString() ?? string.Empty)];
        if (!wantedOverrides.SequenceEqual(gotOverrides, StringComparer.Ordinal))
        {
            found.Add($"{label}: overrides differ, wanted {wantedOverrides.Length} got {gotOverrides.Length}");
        }

        string[] wantedSubscriptions = [.. result.GetProperty("subscriptions").EnumerateArray().Select(row => row.GetProperty("event").GetString() ?? string.Empty)];
        if (!wantedSubscriptions.SequenceEqual(decision.Subscriptions.Select(row => row.Event), StringComparer.Ordinal))
        {
            found.Add($"{label}: subscriptions differ, wanted {string.Join(",", wantedSubscriptions)} got {string.Join(",", decision.Subscriptions.Select(row => row.Event))}");
        }

        // A consultation that was asked and failed is reported as not consulted, with the reason consult_failed.
        bool policyAsked = result.GetProperty("consulted").GetBoolean() || result.GetProperty("absenceReason").GetString() == "consult_failed";
        if (policyAsked != decision.Consult)
        {
            found.Add($"{label}: consulted differs, wanted {policyAsked}");
        }

        return found;
    }

    /// <summary>Rebuilds the playback of a recorded beat from its facts.</summary>
    /// <remarks>
    /// <para>Purpose: The marches, the losses and who rolled a ranged or air die are what the export keeps of a beat.</para>
    /// <para>When to use: By <see cref="Differences"/>.</para>
    /// <para>Expected outcome: A playback with those facts. It holds no kill.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle after the beat.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="facts">The recorded facts of the beat.</param>
    private static BeatPlayback Playback(MatchState state, Battle battle, string[] names, JsonElement facts)
    {
        Owner OwnerOfName(string name) => Owner.Of(state.Seats[Array.IndexOf(names, name)].Id);
        Owner OwnerOfId(SubUnitId id) => Owner.Of(state.Seats.First(seat => seat.Code == id.Parent.Side).Id);
        ImmutableArray<PlaybackMarch> moves = [.. facts.GetProperty("moves").EnumerateArray().Select(row => new PlaybackMarch(SubUnitId.TryParse(row[0].GetString())!.Value, HexCell.Parse(row[1].GetString()!), HexCell.Parse(row[2].GetString()!), null))];
        SubUnit[] Lost(string field) => [.. facts.GetProperty(field).EnumerateArray().Select(row => new SubUnit(SubUnitId.TryParse(row[0].GetString())!.Value, OwnerOfName(row[1].GetString()!), SubUnitId.TryParse(row[0].GetString())!.Value.Parent.Type, HexCell.Parse(row[2].GetString()!)))];
        HashSet<Owner> fired = [.. facts.GetProperty("dice").EnumerateArray().SelectMany(group => group.EnumerateArray()).Where(die => die[0].GetString() is "ranged" or "airStrike").Select(die => OwnerOfName(die[1].GetString()!))];
        bool twoParty = battle.Parties.Shape == BattleShape.TwoParty;
        return new BeatPlayback
        {
            LeadMoves = [.. moves.Where(move => twoParty ? OwnerOfId(move.Unit) == battle.Parties.Lead : false)],
            OpposingMoves = [.. moves.Where(move => twoParty ? OwnerOfId(move.Unit) != battle.Parties.Lead : OwnerOfId(move.Unit) == battle.Parties.Opposing)],
            RangedRemoved = [.. Lost("rangedLosses")],
            MeleeRemoved = [.. Lost("meleeLosses")],
            LeadFired = fired.Contains(battle.Parties.Lead),
            OpposingFired = fired.Contains(battle.Parties.Opposing),
        };
    }
}
