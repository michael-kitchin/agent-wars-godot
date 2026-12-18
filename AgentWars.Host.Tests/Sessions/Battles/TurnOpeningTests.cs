using AgentWars.Core.Battles;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Covers the AI sides planning a turn while an offered battle is open.</summary>
/// <remarks>
/// <para>Purpose: In the reference the sides are asked about the turn first, and the battle waits for their plans. These tests check the gate, the order of the calls and the opening of planning.</para>
/// <para>When to use: Run with the Host tests.</para>
/// <para>Expected outcome: Every case passes, and none waits for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
public sealed class TurnOpeningTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A reply that holds the line and gives no order.</summary>
    /// <remarks>
    /// <para>Purpose: A reply that both the turn's consultation and the beat's accept.</para>
    /// <para>When to use: As the answer of a fake model.</para>
    /// <para>Expected outcome: A reply with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>Makes the setup of a two-turn match that opens with a battle between seats 1 and 2.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test the same opening: two model-led seats and one battle on the first hex.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: A setup with messages off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ModelSessionSetup Setup() => new()
    {
        Messages = false,
        TurnLimit = 2,
        WaitsForObserver = false,
        Prepare = opening =>
        {
            MatchState contested = BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
            return BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
        },
    };

    /// <summary>Tells whether a request asks for the orders of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the calls of the battle from the calls of the turn.</para>
    /// <para>When to use: In the fake model.</para>
    /// <para>Expected outcome: True for a battle prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static bool IsBattleCall(AgentWars.Core.ModelCalls.ChatRequest request) =>
        request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);

    /// <summary>The battle waits at its first beat until both seats have answered for the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the gate: no beat is asked or played while a seat is asked about the turn, and the turn is asked about once for each seat.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: While the answers are held, the gate is closed, the battle is open at its first beat and no battle call was made. After the release the battle ends and planning opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheBattleWaitsForThePlansOfTheTurn()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int turnCalls = 0;
        int battleCalls = 0;
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (IsBattleCall(request))
            {
                Interlocked.Increment(ref battleCalls);
                return FakeModelCalls.Text(Orders);
            }

            Interlocked.Increment(ref turnCalls);
            await release.Task.WaitAsync(token);
            return FakeModelCalls.Text(Orders);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup());
        await harness.WaitUntilAsync(() => Volatile.Read(ref turnCalls) >= 2);
        int firstBeat = harness.Match.State.Battle!.Beat;

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(firstBeat, harness.Match.State.Battle.Beat);
        Assert.Equal(0, Volatile.Read(ref battleCalls));
        Assert.Equal(0, harness.Session.Opening.PlanningOpenings);

        release.SetResult();
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        await harness.WaitUntilAsync(() => harness.Session.Opening.PlanningOpenings >= 1);

        Assert.True(Volatile.Read(ref battleCalls) >= 2);
        Assert.Equal(2, Volatile.Read(ref turnCalls));
        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
    }
}
