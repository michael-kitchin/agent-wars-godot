using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Consultations;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Consultations;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Tests.Talk;
using AgentWars.Core.Tests.Turns;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Plays each match with battles on from its own opening, step by step, and never takes a state from the file.</summary>
/// <remarks>
/// <para>Purpose: Every other comparison starts a step from the tables that the reference wrote before it, so a small error of the port is cleared at the next step. Here each step starts from the state that the port left, with the exported orders, replies, draws and beats fed in file order, so an error that grows from turn to turn shows.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Each step ends with the tables that the file holds for it.</para>
/// <para>Exceptions: An assertion failure.</para>
/// </remarks>
public sealed class BattleMatchPlayedThroughTests
{
    /// <summary>The cause named in the list of differences.</summary>
    /// <remarks>
    /// <para>Purpose: The cause named in the list of differences.</para>
    /// <para>When to use: By the list of differences of the chain test.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Carried = "an AI unit whose move is refused stays aboard its carrier, and the match played on from the port's own state keeps it aboard (the reply of turn 8 sends armor a1-t2 from its ship at sea to a hex it cannot reach)";

    /// <summary>The text that each carried difference has after its step name.</summary>
    /// <remarks>
    /// <para>Purpose: The text that each carried difference has after its step name.</para>
    /// <para>When to use: By the list of differences of the chain test.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string CarriedText = ": cargo: the port has 3 rows and the reference 2; only the port [a1-t2|a1-n1], only the reference []";

    /// <summary>Names the steps of quiet-front after the turn-8 consultation of the seat `opponent`, which still hold the passenger aboard.</summary>
    /// <remarks>
    /// <para>Purpose: The chain goes on from the port's own state, so the passenger that stays aboard after the one refused move shows in every later compared table until it ends: the three consultations of turn 8, five talks, four beats of each of the two seats that fight, and one more beat of the third.</para>
    /// <para>When to use: By the list of differences of the chain test.</para>
    /// <para>Expected outcome: 17 step names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<string> CarriedPassenger() =>
    [
        "turn 8 opponent", "turn 8 opponent2", "turn 8 opponent3",
        .. Enumerable.Repeat("turn 8 talk", 5),
        .. Enumerable.Range(1, 4).Select(beat => $"opponent beat {beat}"),
        .. Enumerable.Range(1, 4).Select(beat => $"opponent3 beat {beat}"),
        "opponent3 beat 4",
    ];

    /// <summary>Plays all three matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the port plays the exported talks, consultations, turns and battles from state to state as the reference did.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The counted steps, and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task EveryMatchPlaysOnFromItsOwnStates()
    {
        List<string> differences = [];
        Dictionary<string, int> played = [];
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            var chain = new Chain(ReplayMatch.Of(ExportedBattleMatch.Match(name), true));
            for (int index = 0; index < chain.Replay.Match.Steps.Length; index++)
            {
                string kind = chain.Replay.Match.Steps[index].Kind;
                played[kind] = played.GetValueOrDefault(kind) + 1;
                try
                {
                    differences.AddRange(await chain.PlayAsync(index));
                }
                catch (InvalidDataException problem)
                {
                    differences.Add($"{name} step {index} {kind}: {problem.Message}");
                }
            }
        }

        Assert.Equal("talk=75 consult=157 gather=22 turn=22 start=13 beat=42 afterBeat=29 end=13", string.Join(' ', played.OrderBy(entry => entry.Key == "talk" ? 0 : entry.Key == "consult" ? 1 : entry.Key == "gather" ? 2 : entry.Key == "turn" ? 3 : entry.Key == "start" ? 4 : entry.Key == "beat" ? 5 : entry.Key == "afterBeat" ? 6 : 7).Select(entry => $"{entry.Key}={entry.Value}")));
        NamedDifferences.Check(differences, [.. CarriedPassenger().Select(where => new NamedDifference(Carried, $"battle-match/quiet-front {where}{CarriedText}"))]);
    }

    /// <summary>A changed row of the reference is reported by the first turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison can fail, by changing one unit row of the first turn's tables after it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The steps before the turn agree, and the turn names the units table.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AChangedRowOfTheReferenceIsReported()
    {
        ExportedAiMatch match = ExportedBattleMatch.Match(ExportedBattleMatch.MatchNames[0]);
        int turn = match.Steps.ToList().FindIndex(step => step.Kind == "turn");
        ExportedAiMatch changed = match with { Steps = match.Steps.SetItem(turn, match.Steps[turn] with { After = BattleMatchStateTests.Changed(match.Steps[turn].After, "units", _ => true, "birth_country_name") }) };
        var chain = new Chain(ReplayMatch.Of(changed, true));
        List<string> found = [];
        for (int index = 0; index <= turn; index++)
        {
            found.AddRange(await chain.PlayAsync(index));
        }

        Assert.Contains(found, line => line.Contains("units", StringComparison.Ordinal));
        Assert.DoesNotContain(found, line => !line.Contains("units", StringComparison.Ordinal));
    }

    private sealed class Chain(ReplayMatch replay)
    {
        public ReplayMatch Replay { get; } = replay;

        /// <summary>The turns of the known mismatches in the first request of the seat `opponent`.</summary>
        /// <remarks>
        /// <para>Purpose: Only these three requests may differ in their third message, by the damage-under-fog rule. Turns 1 and 6 have other rows on purpose, which the comparison replaces with the port's after checking that they differ.</para>
        /// <para>When to use: By the consultation step of the chain.</para>
        /// <para>Expected outcome: The turn numbers as text.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private static readonly string[] KnownRequests = ["3", "4", "8"];

        // The opening is the first step's tables before anything happened, which also hold the match's options of messages and agreements.
        private MatchState _state = BattleMatchStates.Build(replay.Map, replay.Start, replay.Match, replay.Match.Steps[0].Before);
        private JsonElement? _facts;
        private ExportedAiStep? _gather;

        public async Task<List<string>> PlayAsync(int index)
        {
            ExportedAiStep step = Replay.Match.Steps[index];
            (GameMap map, MatchState start, string[] names, ExportedAiMatch match) = (Replay.Map, Replay.Start, Replay.Names, Replay.Match);
            var chained = new BattleMatchBattleTests.Chained(_state, next => _state = next);
            switch (step.Kind)
            {
                case "talk":
                    return Talk(step);
                case "consult" when step.Json.TryGetProperty("beat", out _):
                    return await BattleConsultationReplayTests.ReplayAsync(Replay, step, (_state, _state.Battle ?? throw new InvalidDataException($"{Replay.Name}: no open battle before a battle consultation.")), ExportedBattleMatch.Text, (true, next => _state = next));
                case "consult":
                    return await ConsultAsync(step);
                case "afterBeat":
                    // The reference clears a seat's combat marks when the consultation that the policy asked for after a beat succeeds, and the host does the same when the plan settles.
                    foreach (JsonElement consulted in step.Json.GetProperty("results").EnumerateArray().Where(row => row.GetProperty("consulted").GetBoolean()))
                    {
                        SeatId seat = _state.Seats[Array.IndexOf(names, consulted.GetProperty("seat").GetString())].Id;
                        _state = _state.WithSeat(seat, own => own with { Memory = own.Memory with { CombatSinceConsultation = [] } });
                    }

                    return [];
                case "gather":
                    _gather = step;
                    Meet(step);
                    return [];
                case "turn":
                    (List<string> found, TurnResult result, _) = ExportedAiTurnTests.PlayChained(map, start, names, step, _gather ?? throw new InvalidDataException("A turn follows a _gather."), _state);
                    _state = result.State;
                    _facts = step.Json.GetProperty("facts");
                    return found;
                case "start":
                    return BattleMatchBattleTests.StartDifferences(Replay.Name, match, index, map, start, chained);
                case "beat":
                    return BattleMatchBattleTests.BeatDifferences(Replay.Name, match, index, map, start, chained);
                case "end":
                    return BattleMatchBattleTests.EndDifferences(Replay.Name, match, index, map, start, chained);
                default:
                    return [];
            }
        }

        private async Task<List<string>> ConsultAsync(ExportedAiStep step)
        {
            var kind = new ReplayKind(ExportedBattleMatch.Text, true, AiComparison.AllTables, (_, _) => _state);
            List<string> found = await ConsultationReplayTests.ReplayAsync(Replay, step, kind, next => _state = next);

            // Known Mismatches in doc/parity-gate.md: three requests of `campaign` list the city cells of a hex that the seat has not explored, which the damage-under-fog rule shows as printed. The prompt tests compare those requests line by line.
            found.RemoveAll(line => KnownRequests.Any(prefix => line.StartsWith($"{Replay.Name} turn {prefix} opponent call 0 message 2:", StringComparison.Ordinal)));
            return found;
        }

        private List<string> Talk(ExportedAiStep step)
        {
            int turn = step.Json.GetProperty("turn").GetInt32();
            string label = $"{Replay.Name} turn {turn} talk";
            List<string> found = [];
            if (step.Json.TryGetProperty("evaluations", out JsonElement evaluations))
            {
                foreach (JsonElement evaluation in evaluations.EnumerateArray())
                {
                    SeatId seat = _state.Seats[Array.IndexOf(Replay.Names, evaluation.GetProperty("seat").GetString())].Id;
                    TurnFacts? turnFacts = turn <= 1 || _facts is null ? null : ExportedTurnFacts.Of(_state, Replay.Names, _facts.Value);
                    _state = ConsultEvents.Evaluate(Replay.Map, _state, seat, turnFacts, ConsultMode.Events, true).State;
                }
            }

            JsonElement first = step.Json.GetProperty("spoken")[0];
            (BattleId, int)? scope = first.GetProperty("battle").ValueKind == JsonValueKind.String ? (new BattleId(first.GetProperty("battle").GetString() ?? string.Empty), first.GetProperty("beat").GetInt32()) : null;
            double[] recorded = [.. step.Json.GetProperty("limitDraws").EnumerateArray().Select(draw => draw.GetDouble())];
            ImmutableSortedDictionary<int, TalkResult> results = ExportedTalkRoundTests.ResultsOf(step, _state, Replay.Names);
            if (scope is null)
            {
                var draws = new ListedSources(recorded);
                _state = TalkResults.Store(Replay.Map, _state, turn, results, draws).State;
                if (draws.Left != 0)
                {
                    found.Add($"{label}: {draws.Left} exported draws were left over");
                }
            }
            else
            {
                _state = ExportedBattleTalkRoundTests.StoreWithRecordedDraws(Replay.Map, _state, turn, results, recorded, scope, label, found).State;
            }

            found.AddRange(AiComparison.Differences(label, Replay.Map, _state, Replay.Names, step.After, AiComparison.TalkTables));
            return found;
        }

        // The script of a match with battles moves units onto a hex after the commanders have planned, and the next step plays on from there.
        private void Meet(ExportedAiStep step)
        {
            if (!step.Json.TryGetProperty("meet", out JsonElement meeting) || meeting.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            HexCell hex = HexCell.Parse(meeting.GetProperty("hex").GetString() ?? string.Empty);
            HashSet<AgentWars.Core.Units.UnitId> ids = [.. meeting.GetProperty("ids").EnumerateArray().Select(CombatStates.Id)];
            // The script moves the units in the database and cancels their standing orders, and the reference then reads what each side sees.
            _state = _state with { Units = [.. _state.Units.Select(unit => ids.Contains(unit.Id) ? unit with { Cell = hex } : unit)], StandingOrders = _state.StandingOrders.RemoveRange(ids) };
            _state = IntelRefresh.Apply(Replay.Map, _state, new Dictionary<Owner, ImmutableSortedSet<HexCell>>());
        }
    }
}
