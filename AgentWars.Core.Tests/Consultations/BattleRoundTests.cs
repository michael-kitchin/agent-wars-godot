using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Tests the order in which a battle beat's talks and consultations run.</summary>
/// <remarks>
/// <para>Purpose: Proves which seats are launched and that every talk settles before any consultation starts.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: All cases pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleRoundTests
{
    /// <summary>Reads a recorded battle between two AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cases a battle with two parties.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Battle Duel()
    {
        ExportedAiMatch match = ExportedBattleAi.Match("duel");
        (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = match.Steps.First(candidate => candidate.Kind == "consult");
        MatchState state = AiStates.Build(map, start, names, step.Before);
        using System.Text.Json.JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
        return ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
    }

    /// <summary>Checks that the lead is launched first and a decided plan is skipped.</summary>
    /// <remarks>
    /// <para>Purpose: The reference launches the lead party and then the opposing one, and leaves a seat whose stored plan has orders or exit.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both seats in order, then only the other seat once one plan is decided, and none when the host launches no one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLeadIsLaunchedFirstAndADecidedPlanIsSkipped()
    {
        Battle battle = Duel();
        SeatId lead = battle.Parties.Lead.Seat!.Value;
        SeatId opposing = battle.Parties.Opposing.Seat!.Value;
        Assert.Equal([lead, opposing], BattleRound.Launchable(battle, BattlePlans.Empty, _ => true));
        BeatOrders exit = BeatOrders.None with { ExitBattle = true };
        BattlePlans plans = BattlePlans.Empty.Store(battle.Id, lead, exit).Store(battle.Id, opposing, BeatOrders.None);
        Assert.Equal([opposing], BattleRound.Launchable(battle, plans, _ => true));
        Assert.Empty(BattleRound.Launchable(battle, BattlePlans.Empty, _ => false));
    }

    /// <summary>Checks that every talk settles before any consultation starts.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations read the messages that the talks wrote, so the talks come first and the host settles them between the two.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The log shows all talks, then the settlement, then all consultations, and the results come back in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryTalkSettlesBeforeAnyConsultationStarts()
    {
        ImmutableArray<SeatId> seats = [new SeatId(1), new SeatId(2)];
        List<string> log = [];
        var release = new TaskCompletionSource();
        var secondTalked = new TaskCompletionSource();
        void Write(string line)
        {
            lock (log)
            {
                log.Add(line);
            }
        }

        Task<ImmutableArray<(SeatId Seat, int Result)>> round = BattleRound.RunAsync(
            seats,
            async seat =>
            {
                if (seat.Number == 1)
                {
                    await release.Task;
                }

                Write($"talk {seat.Number}");
                if (seat.Number == 2)
                {
                    secondTalked.SetResult();
                }

                return seat.Number;
            },
            _ =>
            {
                Write("settle");
                return Task.CompletedTask;
            },
            seat =>
            {
                Write($"consult {seat.Number}");
                return Task.FromResult(seat.Number * 10);
            },
            TestContext.Current.CancellationToken);
        await secondTalked.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        Assert.False(round.IsCompleted);
        lock (log)
        {
            Assert.Equal(["talk 2"], log);
        }

        release.SetResult();
        ImmutableArray<(SeatId Seat, int Result)> results = await round.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        Assert.Equal([(new SeatId(1), 10), (new SeatId(2), 20)], results);
        Assert.Equal(["talk 2", "talk 1", "settle", "consult 1", "consult 2"], log);
    }
}
