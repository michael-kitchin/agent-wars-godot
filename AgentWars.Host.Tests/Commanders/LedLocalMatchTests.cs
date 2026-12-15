using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks a local match in which a model leads one seat.</summary>
/// <remarks>
/// <para>Purpose: The new-game screen gives a seat a key and a model. The match must call the model for that seat only, with the key, and play the others as before.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The led seat asks the server, a seat with no setup or no model makes no call, and a led seat without a shelf is refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LedLocalMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: The key that the server must see and nothing else may.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real-led";

    /// <summary>A reply that plans nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The led seat gets a valid plan with no orders.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A chat completion with an empty plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string EmptyPlan = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    /// <summary>Makes a request for a human and two AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The usual shape of a game with two opponents.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A request that carries the setups and the shelf.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder of the match file.</param>
    /// <param name="shelf">The shelf, or null.</param>
    /// <param name="commanders">The setups, one for each seat.</param>
    private static LocalMatchRequest Request(TemporaryFolder folder, ModelShelf? shelf, params CommanderSetup?[] commanders) =>
        new([new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai), new SeatRequest(SeatKind.Ai)], 1, folder.Path) { Commanders = [.. commanders], Models = shelf };

    /// <summary>Plays the first turn.</summary>
    /// <remarks>
    /// <para>Purpose: The human readies with no orders and the test waits for the second turn's view.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Returns once the view of turn 2 arrived.</para>
    /// <para>Exceptions: <see cref="TimeoutException"/> after five minutes.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    private static async Task PlayFirstTurnAsync(LocalMatch match)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await match.Client.SendAsync(new ClaimSeatRequest(new SeatId(1)), token);
        await match.Client.SendAsync(new ReadyRequest(1, OrderSet.Empty), token);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromMinutes(5));
        while (await match.Client.ReceiveAsync(limit.Token) is { } message)
        {
            if (message is SeatViewUpdate { View.TurnNumber: 2 })
            {
                return;
            }
        }
    }

    /// <summary>A seat with a key and a model asks the server.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the setup reaches the call.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A chat request with the key as its bearer token arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALedSeatAsksTheServerWithItsKey()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        for (int index = 0; index < 20; index++)
        {
            server.Enqueue(ScriptedReply.Text(200, EmptyPlan));
        }

        using var shelf = new ModelShelf(server.Address);
        var setup = new CommanderSetup(new ApiKey(FakeKey), "scripted/one", null, ProviderSort.Throughput);
        await using LocalMatch match = await LocalMatch.StartAsync(Request(folder, shelf, null, setup, null), maps.Map, TestContext.Current.CancellationToken);

        await PlayFirstTurnAsync(match);

        Assert.Contains(server.Requests, request => request.Path.EndsWith("chat/completions", StringComparison.Ordinal)
            && request.Headers.TryGetValue("Authorization", out string? bearer) && bearer == "Bearer " + FakeKey);
    }

    /// <summary>A seat with no key or no model is played by the built-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that nothing is asked of the server when no setup can plan.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn resolves and the server saw no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatWithoutAKeyOrAModelIsBuiltIn()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        using var shelf = new ModelShelf(server.Address);
        CommanderSetup noKey = new(null, "scripted/one", null, ProviderSort.Throughput);
        CommanderSetup noModel = new(new ApiKey(FakeKey), null, null, ProviderSort.Throughput);
        await using LocalMatch match = await LocalMatch.StartAsync(Request(folder, shelf, null, noKey, noModel), maps.Map, TestContext.Current.CancellationToken);

        await PlayFirstTurnAsync(match);

        Assert.Empty(server.Requests);
    }

    /// <summary>No setups at all play as before.</summary>
    /// <remarks>
    /// <para>Purpose: A request without commanders and without a shelf is the old request.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoSetupsPlayAsBefore()
    {
        using var folder = new TemporaryFolder();
        await using LocalMatch match = await LocalMatch.StartAsync(Request(folder, null), maps.Map, TestContext.Current.CancellationToken);

        await PlayFirstTurnAsync(match);
    }

    /// <summary>A led seat needs the shelf of the client.</summary>
    /// <remarks>
    /// <para>Purpose: The shelf owns the client that makes the calls.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An argument exception, and no match file left open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALedSeatWithoutAShelfIsRefused()
    {
        using var folder = new TemporaryFolder();
        var setup = new CommanderSetup(new ApiKey(FakeKey), "scripted/one", null, ProviderSort.Throughput);

        await Assert.ThrowsAsync<ArgumentException>(() => LocalMatch.StartAsync(Request(folder, null, null, setup, null), maps.Map, TestContext.Current.CancellationToken));
    }
}
