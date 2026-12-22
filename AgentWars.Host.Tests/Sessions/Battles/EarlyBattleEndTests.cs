using System.Collections.Concurrent;
using AgentWars.Core.Battles;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks what a battle that a player leaves before its beat resolves does to a party's model call that is still out.</summary>
/// <remarks>
/// <para>Purpose: The call must end with the battle, so that the seat never has two calls at once, and its board must show the seat's newer call and not the old one's answer.</para>
/// <para>When to use: Run by the test runner, against a model server on this machine.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class EarlyBattleEndTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Tells whether a request is a battle beat's orders call.</summary>
    /// <param name="request">The request.</param>
    private static bool IsBattle(ChatRequest request) =>
        request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);

    /// <summary>A human who leaves a battle that they started during planning ends the model-led party's beat call before its turn is asked again.</summary>
    /// <remarks>
    /// <para>Purpose: Before the fix the beat call ran on until its deadline beside the seat's new turn call, and its answer then marked the seat Ready while the turn call still ran.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The beat call is cancelled while the match runs, every call that starts after it is a turn call, and the board shows the seat Planning while that turn call is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task LeavingABattleEndsTheBeatCallThatIsStillOut()
    {
        ConcurrentQueue<string> events = [];
        CancellationToken? beat = null;
        ConcurrentQueue<bool> beatEndedAtTurnStart = [];
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            string kind = IsBattle(request) ? "beat" : "turn";
            if (kind == "beat")
            {
                beat = token;
            }
            else if (beat is { } cut)
            {
                // The call's own catch block may run after the next call starts, so the order is read from the token, which the host cancels first.
                beatEndedAtTurnStart.Enqueue(cut.IsCancellationRequested);
            }

            events.Enqueue($"{kind} started");
            try
            {
                await Task.Delay(Timeout.Infinite, token);
            }
            catch (OperationCanceledException)
            {
                events.Enqueue($"{kind} cancelled");
                throw;
            }

            return FakeModelCalls.Text(Orders);
        });
        var news = new CommanderNews();
        var setup = new ModelSessionSetup
        {
            News = news,
            TurnLimit = 2,
            WaitsForObserver = false,
            LedSeats = new HashSet<int> { 2 },
            Prepare = opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2),
        };
        await using var harness = new ModelSessionHarness(maps.Map, "HA", calls, setup);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => events.Contains("turn started"));

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await harness.WaitUntilAsync(() => events.Contains("beat started"));
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => events.Contains("beat cancelled") && events.Count(item => item == "turn started") == 2);
        CommanderStatus? shown = null;
        await harness.WaitUntilAsync(() =>
        {
            while (news.TryRead(out CommanderNewsItem? item))
            {
                if (item!.Kind == CommanderNewsKind.Status && item.Seat == new SeatId(2) && item.Status is { } status)
                {
                    shown = status;
                }
            }

            return shown?.State == CommanderState.Planning && events.Count(item => item == "turn started") == 2;
        });

        Assert.False(harness.Running.IsCompleted);
        string[] order = [.. events];
        Assert.Equal([true], beatEndedAtTurnStart);
        Assert.Single(order, item => item == "beat started");
    }
}
