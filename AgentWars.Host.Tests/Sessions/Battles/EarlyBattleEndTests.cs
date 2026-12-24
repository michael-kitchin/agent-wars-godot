using System.Collections.Concurrent;
using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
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
/// <para>Expected outcome: Every case passes. The cases share the game log, which they read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
[Collection("SharedLogger")]
public sealed class EarlyBattleEndTests : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>The map the cases play on.</summary>
    private readonly MapFixture maps;

    /// <summary>The game log's lines and their levels.</summary>
    private readonly ConcurrentQueue<(LogLevel Level, string Line)> _log = [];

    /// <summary>Reads the game log.</summary>
    /// <param name="maps">The map the cases play on.</param>
    public EarlyBattleEndTests(MapFixture maps)
    {
        this.maps = maps;
        GameLog.Configure(LogLevel.Debug, new Capture(_log));
    }

    /// <summary>Gives the game log back.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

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
    /// <para>Expected outcome: The beat call is cancelled while the match runs, every call that starts after it is a turn call, and the board shows the seat Planning while that turn call is out. The log says that the calls ended and the consultation stopped, at the debug level, and no error says that the beat's consultation gave no plan.</para>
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
        Assert.Contains(_log, entry => entry.Line.Contains("Ended the calls of battle", StringComparison.Ordinal) && entry.Level == LogLevel.Debug);

        // The cancelled call's catch block writes its line in its own time, so the case waits for it.
        await harness.WaitUntilAsync(() => _log.Any(entry => entry.Line.Contains("The consultation of seat2 for beat", StringComparison.Ordinal) && entry.Line.Contains("was stopped", StringComparison.Ordinal)));
        Assert.Contains(_log, entry => entry.Line.Contains("was stopped", StringComparison.Ordinal) && entry.Level == LogLevel.Debug);

        // Tests outside the shared collection may write to the log meanwhile, so only this case's own failure lines are checked.
        Assert.DoesNotContain(_log, entry => entry.Level == LogLevel.Error && (entry.Line.Contains("gave no plan", StringComparison.Ordinal) || entry.Line.Contains("the attempt ended as", StringComparison.Ordinal)));
    }

    /// <summary>A sink that keeps lines with their levels.</summary>
    /// <param name="lines">Where the lines go.</param>
    private sealed class Capture(ConcurrentQueue<(LogLevel Level, string Line)> lines) : ILogSink
    {
        /// <summary>Keeps one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => lines.Enqueue((level, line));
    }
}
