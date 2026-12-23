using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Consultations;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Commanders;

/// <summary>Tests the battle forms of the model-led and scripted commanders.</summary>
/// <remarks>
/// <para>Purpose: Proves that a commander plans a recorded beat from the recorded replies, asks nothing for a seat with no unit that can act, talks only when messages are on, and that a scripted commander gives an empty plan.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: All cases pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleCommanderTests
{
    /// <summary>The model that the cases consult.</summary>
    /// <remarks>
    /// <para>Purpose: A made-up key and model, because the replies are scripted.</para>
    /// <para>When to use: Passed to each commander.</para>
    /// <para>Expected outcome: A seat model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    /// <summary>One recorded consultation, with the battle before it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cases a recorded battle and its replies.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A record that holds the map, the state with the battle, the seat, the recorded step and the notes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed record Recorded(GameMap Map, MatchState State, SeatId Seat, ExportedAiStep Step, BattleConsultInput Input);

    /// <summary>Reads the first recorded consultation that ended with orders.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the case's battle the way the replay tests do.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The recorded consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Recorded Read()
    {
        ExportedAiMatch match = ExportedBattleAi.Match("truce");
        (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = match.Steps.First(candidate => candidate.Kind == "consult" && candidate.Json.GetProperty("answer").GetProperty("success").GetBoolean() && candidate.Json.GetProperty("answer").GetProperty("orders").GetArrayLength() > 0);
        MatchState state = AiStates.Build(map, start, names, step.Before);
        using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
        Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        return new Recorded(map, state with { Battle = battle }, state.Seats[Array.IndexOf(names, seatName)].Id, step, new BattleConsultInput([.. Battles.Briefing.ExportedBattleBriefingTests.NotesOf(step, seatName, battle, state, names)]));
    }

    /// <summary>Makes the scripted service that serves a recorded consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Answers each request with the next recorded reply.</para>
    /// <para>When to use: By the cases that consult a model.</para>
    /// <para>Expected outcome: A scripted service.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorded">The recorded consultation.</param>
    private static ScriptedModelCalls Serve(Recorded recorded)
    {
        ImmutableArray<JsonElement> exchanges = [.. recorded.Step.Json.GetProperty("exchanges").EnumerateArray()];
        string system = ExportedBattleAi.Text(recorded.Step.Json.GetProperty("prompt")[0][1]);
        ModelFacts facts = ConsultationReplayTests.FactsOf(recorded.Step, system, recorded.Step.Json.GetProperty("prompt").GetArrayLength());
        return new ScriptedModelCalls(facts, (index, _) => index < exchanges.Length ? ChatResult.Success(ConsultationReplayTests.CompletionOf(exchanges[index].GetProperty("reply"))) : ChatResult.Failure("no more replies"));
    }

    /// <summary>Checks that a model-led commander plans a recorded beat.</summary>
    /// <remarks>
    /// <para>Purpose: The plan holds the orders of the answer and the seat's memory of the beat.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A finished plan with as many moves as the answer, and the beat's strategy in the seat's memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelLedCommanderPlansARecordedBeat()
    {
        Recorded recorded = Read();
        ScriptedModelCalls calls = Serve(recorded);
        var commander = new ModelCommander(calls, Model, new ConsultSettings { EnabledGroups = ["planning", "assessment", "estimation"], UsePrecomputation = false });
        BattleModelPlan plan = await commander.PlanBeatAsync(recorded.Map, recorded.State, recorded.Seat, recorded.Input, TestContext.Current.CancellationToken);
        Assert.Equal(ConsultOutcomeKind.Finished, plan.Outcome);
        Assert.NotNull(plan.Orders);
        Assert.Equal(recorded.Step.Json.GetProperty("answer").GetProperty("orders").GetArrayLength(), plan.Orders.Moves.Length);
        Assert.Equal(recorded.Step.Json.GetProperty("answer").GetProperty("strategy").GetString(), plan.Strategy);
        Assert.Equal(plan.ToolCounts["planning"], recorded.Step.Json.GetProperty("answer").GetProperty("toolInvocationCounts").GetProperty("planning").GetInt32());
        Assert.NotNull(plan.Planning);
        Assert.Contains(plan.Planning.Memory.BattleBeats, row => row.Beat == recorded.State.Battle!.Beat && row.Strategy is { Length: > 0 });
    }

    /// <summary>Checks that a seat with nothing to command is not asked.</summary>
    /// <remarks>
    /// <para>Purpose: The reference answers an empty roster with a success and no orders, without a model call.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Empty orders, no planning and no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatWithNoUnitToCommandIsNotAsked()
    {
        Recorded recorded = Read();
        ScriptedModelCalls calls = Serve(recorded);
        Battle battle = recorded.State.Battle!;
        MatchState empty = recorded.State with { Battle = battle with { SubUnits = [.. battle.SubUnits.Where(unit => unit.Owner != Owner.Of(recorded.Seat))] } };
        var commander = new ModelCommander(calls, Model, new ConsultSettings { EnabledGroups = ["planning"], UsePrecomputation = false });
        BattleModelPlan plan = await commander.PlanBeatAsync(recorded.Map, empty, recorded.Seat, recorded.Input, TestContext.Current.CancellationToken);
        Assert.NotNull(plan.Orders);
        Assert.True(plan.Orders.IsEmpty);
        Assert.Null(plan.Planning);
        Assert.Empty(calls.Requests);
        Assert.Equal(BattleModelPlan.NoUnitsInBattle, plan.AbsenceReason);
        Assert.False(plan.OnlyMissilesRemain);
    }

    /// <summary>Checks that a seat with only missiles is not asked.</summary>
    /// <remarks>
    /// <para>Purpose: A missile cannot act in a battle, so the reference does not call the model for a seat that has nothing else.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The absence reason, the missiles flag and no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatWithOnlyMissilesIsNotAsked()
    {
        Recorded recorded = Read();
        ScriptedModelCalls calls = Serve(recorded);
        Battle battle = recorded.State.Battle!;
        MatchState missiles = recorded.State with { Battle = battle with { SubUnits = [.. battle.SubUnits.Select(unit => unit.Owner == Owner.Of(recorded.Seat) ? unit with { Type = AgentWars.Core.Units.UnitType.Missile } : unit)] } };
        var commander = new ModelCommander(calls, Model, new ConsultSettings { EnabledGroups = ["planning"], UsePrecomputation = false });
        BattleModelPlan plan = await commander.PlanBeatAsync(recorded.Map, missiles, recorded.Seat, recorded.Input, TestContext.Current.CancellationToken);
        Assert.True(plan.OnlyMissilesRemain);
        Assert.Equal(BattleModelPlan.NoUnitsInBattle, plan.AbsenceReason);
        Assert.Empty(calls.Requests);
    }

    /// <summary>Checks that a commander with messages off does not talk.</summary>
    /// <remarks>
    /// <para>Purpose: The talk of a battle follows the same switch as the talk of a turn.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A silent result that names the abstaining, and no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACommanderWithMessagesOffDoesNotTalkInABattle()
    {
        Recorded recorded = Read();
        ScriptedModelCalls calls = Serve(recorded);
        var commander = new ModelCommander(calls, Model, new ConsultSettings { Messages = false });
        TalkResult result = await commander.TalkInBattleAsync(recorded.Map, recorded.State, recorded.Seat, recorded.Input, TestContext.Current.CancellationToken);
        Assert.Equal(TalkSilence.Abstained, result.Silence);
        Assert.Empty(calls.Requests);
    }

    /// <summary>Checks that a scripted commander gives an empty plan and says nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted commander's units fire through the beat's sweep, and it never sets exit.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Empty orders without exit, no planning and a silent talk.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AScriptedCommanderGivesAnEmptyBattlePlan()
    {
        Recorded recorded = Read();
        var commander = new ScriptedCommander(TimeSpan.Zero);
        BattleModelPlan plan = await commander.PlanBeatAsync(recorded.Map, recorded.State, recorded.Seat, recorded.Input, TestContext.Current.CancellationToken);
        TalkResult talk = await commander.TalkInBattleAsync(recorded.Map, recorded.State, recorded.Seat, recorded.Input, TestContext.Current.CancellationToken);
        Assert.NotNull(plan.Orders);
        Assert.True(plan.Orders.IsEmpty);
        Assert.False(plan.Orders.ExitBattle);
        Assert.Null(plan.Planning);
        Assert.Equal(TalkSilence.Abstained, talk.Silence);
    }
}
