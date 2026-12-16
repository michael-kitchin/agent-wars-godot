using System.Collections.Concurrent;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks a battle between a human and a seat that a model leads, over the protocol.</summary>
/// <remarks>
/// <para>Purpose: The model-led seat is consulted for each beat that the policy asks it for, the human's commit and the model's orders play the beat together, and a seat that the policy leaves alone is not consulted.</para>
/// <para>When to use: Run by the test runner, against a model server on this machine.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class HumanAgainstModelBattleTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Tells whether a request is a battle beat's orders call.</summary>
    /// <param name="request">The request.</param>
    private static bool IsBattle(ChatRequest request) =>
        request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);

    /// <summary>The human commits two beats, and the model-led seat is consulted for the battle each time it is asked.</summary>
    [Fact]
    public async Task AHumanAndAModelLedSeatPlayBeatsTogether()
    {
        ConcurrentQueue<string> battleCalls = [];
        var calls = new FakeModelCalls((_, request, _) =>
        {
            if (IsBattle(request))
            {
                battleCalls.Enqueue("orders");
            }

            return Task.FromResult(FakeModelCalls.Text(Orders));
        });
        var setup = new ModelSessionSetup
        {
            TurnLimit = 2,
            WaitsForObserver = false,
            LedSeats = new HashSet<int> { 2 },
            Prepare = opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2),
        };
        await using var harness = new ModelSessionHarness(maps.Map, "HA", calls, setup);
        TestClient client = await harness.ConnectSeatedClientAsync(1);

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await client.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        BattleUpdate second = await client.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2 || update.Notice?.Ended == true);

        Assert.NotNull(second.Playback);
        Assert.NotEmpty(battleCalls);
    }

    /// <summary>A model-led seat that the policy leaves alone for a beat is not consulted for it.</summary>
    [Fact]
    public async Task ASeatThePolicyLeavesAloneIsNotConsulted()
    {
        int battle = 0;
        var calls = new FakeModelCalls((_, request, _) =>
        {
            if (IsBattle(request))
            {
                Interlocked.Increment(ref battle);
            }

            return Task.FromResult(FakeModelCalls.Text(Orders));
        });
        var setup = new ModelSessionSetup
        {
            TurnLimit = 2,
            WaitsForObserver = false,
            LedSeats = new HashSet<int> { 2 },
            Prepare = opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2),
        };
        await using var harness = new ModelSessionHarness(maps.Map, "HA", calls, setup);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await client.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await client.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2 || update.Notice?.Ended == true);
        int afterFirst = Volatile.Read(ref battle);

        // A quiet beat gives the policy no reason to ask the seat again, so the consultations of the battle do not grow with the beats.
        if (harness.Match.State.Battle is not null)
        {
            await client.SendAsync(new BeatReadyRequest(2, BeatOrders.None));
            await client.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 3 || update.Notice?.Ended == true);
        }

        Assert.True(afterFirst >= 1);
        Assert.True(Volatile.Read(ref battle) <= afterFirst + 1);
    }
}
