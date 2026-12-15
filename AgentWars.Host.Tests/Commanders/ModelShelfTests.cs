using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Tests.Keys;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks the shelf that holds the model client and the last model list.</summary>
/// <remarks>
/// <para>Purpose: The shelf asks a server on this machine, keeps the last good list, and never repeats the key.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: A good list, an error that repeats the key, and a cancelled refresh.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ModelShelfTests : IDisposable
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: The text that must appear nowhere in a result or the log.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real-shelf";

    /// <summary>A list of two models, the second sorted before the first by name.</summary>
    /// <remarks>
    /// <para>Purpose: The body of a good reply.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Two rows in the order Zed, Alpha.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string GoodList = "{\"data\":[{\"id\":\"z/zed\",\"name\":\"Zed\",\"pricing\":{\"prompt\":\"0.000001\",\"completion\":\"0.000002\"}},{\"id\":\"a/alpha\",\"name\":\"Alpha\",\"reasoning\":{\"default_effort\":\"low\",\"supported_efforts\":[\"low\",\"high\"]}}]}";

    /// <summary>The captured log.</summary>
    /// <remarks>
    /// <para>Purpose: Every test ends by reading it for the key.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Holds the lines at the finest level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly KeyLogSink _sink = new();

    /// <summary>Starts the capture.</summary>
    /// <remarks>
    /// <para>Purpose: The logger is shared, so the tests run one at a time.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The log is at the finest level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelShelfTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Ends the capture.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the logger back.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The log is back at its default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A good reply gives the list and the shelf keeps it.</summary>
    /// <remarks>
    /// <para>Purpose: The popover reads the list without asking again.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The models in the order of their lower-cased names, found by ID, and the request carried the key as a bearer token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AGoodListIsKeptInOrder()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, GoodList));
        using var shelf = new ModelShelf(server.Address);
        ModelListResult result = await shelf.RefreshAsync(new ApiKey(FakeKey), CancellationToken.None);
        Assert.Null(result.Error);
        Assert.Equal(["a/alpha", "z/zed"], shelf.Models.Select(model => model.Id));
        Assert.Equal("Zed", shelf.Find("z/zed")!.Name);
        Assert.Null(shelf.Find("nobody/home"));
        Assert.Contains(server.Requests, request => request.Headers.Values.Any(value => value.Contains(FakeKey, StringComparison.Ordinal)));
        Assert.All(_sink.Lines, line => Assert.DoesNotContain(FakeKey, line, StringComparison.Ordinal));
    }

    /// <summary>An error body that repeats the key reaches the player without it.</summary>
    /// <remarks>
    /// <para>Purpose: A failed refresh is shown in the activity log, and the key must not be in it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The error text, the log and the old list hold no key, and the old list stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnErrorThatRepeatsTheKeyIsShownWithoutIt()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, GoodList));
        server.Enqueue(ScriptedReply.Text(401, $"{{\"error\":{{\"message\":\"No auth for {FakeKey}\"}}}}"));
        server.Enqueue(ScriptedReply.Text(500, $"Bad gateway {FakeKey}"));
        using var shelf = new ModelShelf(server.Address);
        var key = new ApiKey(FakeKey);
        await shelf.RefreshAsync(key, CancellationToken.None);
        ModelListResult unauthorized = await shelf.RefreshAsync(key, CancellationToken.None);
        ModelListResult broken = await shelf.RefreshAsync(key, CancellationToken.None);
        Assert.Equal("Invalid API key", unauthorized.Error);
        Assert.NotNull(broken.Error);
        Assert.DoesNotContain(FakeKey, broken.Error, StringComparison.Ordinal);
        Assert.Equal(2, shelf.Models.Length);
        Assert.All(_sink.Lines, line => Assert.DoesNotContain(FakeKey, line, StringComparison.Ordinal));
    }

    /// <summary>Cancelling a refresh ends it and keeps the list.</summary>
    /// <remarks>
    /// <para>Purpose: The player may close the popover while the list loads.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An operation-cancelled exception, and the models of the first refresh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledRefreshKeepsTheOldList()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, GoodList));
        server.Enqueue(new ScriptedReply { NeverAnswer = true });
        using var shelf = new ModelShelf(server.Address);
        var key = new ApiKey(FakeKey);
        await shelf.RefreshAsync(key, CancellationToken.None);
        using var cancel = new CancellationTokenSource();
        Task<ModelListResult> pending = shelf.RefreshAsync(key, cancel.Token);
        await server.WaitForRequestsAsync(2);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(2, shelf.Models.Length);
        Assert.All(_sink.Lines, line => Assert.DoesNotContain(FakeKey, line, StringComparison.Ordinal));
    }

    /// <summary>A commander plans only when it has a key and a model.</summary>
    /// <remarks>
    /// <para>Purpose: A seat without either is played by the built-in commander.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: CanPlan is true only for both, and the key shows as its placeholder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASetupCanPlanOnlyWithAKeyAndAModel()
    {
        var key = new ApiKey(FakeKey);
        Assert.True(new CommanderSetup(key, "a/b", null, ProviderSort.Throughput).CanPlan);
        Assert.False(new CommanderSetup(null, "a/b", null, ProviderSort.Throughput).CanPlan);
        Assert.False(new CommanderSetup(key, null, null, ProviderSort.Throughput).CanPlan);
        Assert.DoesNotContain(FakeKey, new CommanderSetup(key, "a/b", "high", ProviderSort.Price).ToString(), StringComparison.Ordinal);
        await Task.CompletedTask;
    }
}
