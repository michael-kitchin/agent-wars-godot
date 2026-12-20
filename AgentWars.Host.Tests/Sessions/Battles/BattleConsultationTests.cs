using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using AgentWars.Core.Battles;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that model-led parties of a battle are consulted for each beat.</summary>
/// <remarks>
/// <para>Purpose: Proves that a model's plan is played, that a failed or timed-out consultation still lets the beat resolve, and that a stop ends the match cleanly.</para>
/// <para>When to use: Run by the test runner, against a model server on this machine.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleConsultationTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private static readonly BattleSettings Everything = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private ModelSessionSetup Setup(TimeProvider? time = null, bool messages = false, AgentWars.Host.Commanders.CommanderNews? news = null) => new()
    {
        News = news,
        Messages = messages,
        TurnLimit = 2,
        WaitsForObserver = false,
        Time = time ?? TimeProvider.System,
        Prepare = opening =>
        {
            MatchState contested = BattleScenes.Contested(maps.Map, opening, Everything, 1, 2);
            return BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
        },
    };

    /// <summary>Two model-led seats fight a battle on their own plans.</summary>
    /// <remarks>
    /// <para>Purpose: Each beat asks both models, and the battle ends when quiet beats end it.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The battle ends and each model was asked at least once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoModelLedSeatsFightABattleToItsEnd()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup());

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        Assert.True(calls.Calls >= 2);
    }

    /// <summary>A consultation that fails gives an empty plan and the battle goes on.</summary>
    /// <remarks>
    /// <para>Purpose: A model that is down must not stall a battle.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The battle ends although every call failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedConsultationStillLetsTheBattleEnd()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(ChatResult.Failure("the model is down", 500)));
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup());

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        Assert.True(calls.Calls >= 1);
    }

    /// <summary>A consultation that runs out of time gives an empty plan.</summary>
    /// <remarks>
    /// <para>Purpose: The pool's deadline settles a model that never answers, with the clock moved by the test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: After the deadline the beat resolves with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AConsultationThatRunsOutOfTimeGivesAnEmptyPlan()
    {
        var clock = new ManualTimeProvider();
        var calls = new FakeModelCalls(async (_, _, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return ChatResult.Failure("unreachable", 500);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup(clock));

        // The two calls for the turn come first, and the battle waits for them. A call can start before its deadline is on the clock, so the wait is for both deadlines too.
        await harness.WaitUntilAsync(() => calls.Calls >= 2 && clock.WaitingTimers == 2);
        clock.Advance(AgentWars.Core.Commanders.CommanderPool.ModelDeadline + TimeSpan.FromSeconds(1));

        // Now the battle's own calls start, each with a deadline of its own.
        await harness.WaitUntilAsync(() => calls.Calls >= 4 && clock.WaitingTimers == 2);
        int beat = harness.Match.State.Battle?.Beat ?? 0;

        clock.Advance(AgentWars.Core.Commanders.CommanderPool.ModelDeadline + TimeSpan.FromSeconds(1));

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null || harness.Match.State.Battle.Beat > beat);
    }

    /// <summary>A stop during a battle ends the match cleanly.</summary>
    /// <remarks>
    /// <para>Purpose: Consultations that wait on a model end with the host.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The session's run ends with no fault.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStopDuringABattleEndsTheMatchCleanly()
    {
        var calls = new FakeModelCalls(async (_, _, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return ChatResult.Failure("unreachable", 500);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup());
        await harness.WaitUntilAsync(() => calls.Calls >= 1);

        await harness.StopAsync();

        try
        {
            await harness.Running.WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        }
        catch (OperationCanceledException)
        {
            // A stop ends the run by cancelling it, which is the clean end.
        }

        Assert.True(harness.Running.IsCompleted);
    }

    /// <summary>A seat that was consulted in a battle keeps the consultation's marks in the match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference stamps the turn of the last consultation and clears the losses and combat marks after a battle consultation, as after a strategic one, so the next consultation does not see them as news.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Each seat holds the entry of the first beat in its memory, which only the settled plan could have put there, and has a last consultation turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABattleConsultationStampsTheSeatsLastConsultationTurn()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(FakeModelCalls.Text(
            request.Messages[^1]["content"]!.GetValue<string>().Contains("# Diplomacy: turn", StringComparison.Ordinal) ? """{"messages":[],"stances":[]}""" : Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup());

        await harness.WaitUntilAsync(() => harness.Match.State.Seats.All(seat => seat.Memory.BattleBeats.Any(entry => entry.Beat == 1)));

        Assert.All(harness.Match.State.Seats.Take(2), seat => Assert.True(seat.Memory.LastConsultationTurn > 0));
    }

    /// <summary>The two model-led parties of a battle talk before either is asked for orders, and the words reach the orders prompts.</summary>
    /// <remarks>
    /// <para>Purpose: A battle beat runs one round of talks through the same machinery as a strategic turn: every talk settles before any consultation, the words are stored with the battle and beat, and the consultations read them.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The first four calls are two talks and two orders calls, a stored message carries the battle and its beat, and an orders prompt quotes what the other side said.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheTwoPartiesTalkBeforeEitherIsAskedForOrders()
    {
        ConcurrentQueue<string> kinds = [];
        ConcurrentQueue<string> everything = [];
        ConcurrentQueue<string> ordersPrompts = [];
        var calls = new FakeModelCalls((_, request, _) =>
        {
            string last = request.Messages[^1]["content"]!.GetValue<string>();
            bool talk = last.Contains("# Diplomacy: turn", StringComparison.Ordinal);
            bool battle = talk ? last.Contains("battle beat", StringComparison.Ordinal) : request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);
            if (!battle)
            {
                // The turn's own talk and orders come first, and the battle waits for all of them.
                everything.Enqueue("turn");
                return Task.FromResult(FakeModelCalls.Text(talk ? """{"messages":[],"stances":[]}""" : Orders));
            }

            if (talk)
            {
                kinds.Enqueue("talk");
                everything.Enqueue("talk");

                // The battle prompt names the one side that may be written to.
                string to = Regex.Match(last, @"code (?<code>[^,\s]+),").Groups["code"].Value;
                return Task.FromResult(FakeModelCalls.Text($$"""{"messages":[{"to":"{{to}}","text":"Hold your fire."}],"stances":[]}"""));
            }

            kinds.Enqueue("orders");
            everything.Enqueue("orders");
            ordersPrompts.Enqueue(last);
            return Task.FromResult(FakeModelCalls.Text(Orders));
        });
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup(messages: true));

        await harness.WaitUntilAsync(() => ordersPrompts.Count >= 2);

        Assert.Equal(["talk", "talk", "orders", "orders"], kinds.Take(4));
        Assert.Equal(["turn", "turn", "turn", "turn", "talk", "talk", "orders", "orders"], everything.Take(8));
        Assert.Contains(harness.Match.State.Diplomacy.Messages, message => message.Battle is not null && message.Beat == 1);
        Assert.Contains(ordersPrompts, prompt => prompt.Contains("Hold your fire", StringComparison.Ordinal));
    }

    /// <summary>Each battle consultation counts on the commanders' status board.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts a tactical consultation and its thinking time like a strategic one, and the end-of-match standings read the counts from the board.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Once the battle has ended, the board has counted exactly as many consultations as the models were asked, for the turn and for the beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachBattleConsultationCountsOnTheStatusBoard()
    {
        int battleCalls = 0;
        int allCalls = 0;
        var calls = new FakeModelCalls((_, request, _) =>
        {
            // The turn's own consultation answers first, because the battle waits for it. Both kinds count on the board.
            Interlocked.Increment(ref allCalls);
            if (request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true))
            {
                Interlocked.Increment(ref battleCalls);
            }

            return Task.FromResult(FakeModelCalls.Text(Orders));
        });
        var news = new AgentWars.Host.Commanders.CommanderNews();
        Dictionary<int, AgentWars.Host.Commanders.CommanderStatus> latest = [];
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup(news: news));
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        await harness.WaitUntilAsync(() =>
        {
            while (news.TryRead(out AgentWars.Host.Commanders.CommanderNewsItem? item))
            {
                if (item!.Kind == AgentWars.Host.Commanders.CommanderNewsKind.Status && item.Seat is { } seat && item.Status is { } status)
                {
                    latest[seat.Number] = status;
                }
            }

            return latest.Values.Sum(status => status.Consultations) == Volatile.Read(ref allCalls);
        });

        Assert.True(Volatile.Read(ref battleCalls) >= 2);
        Assert.True(Volatile.Read(ref allCalls) > Volatile.Read(ref battleCalls));
    }
}
