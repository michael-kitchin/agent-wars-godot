using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the replay requests that a session answers from its match file.</summary>
/// <remarks>
/// <para>Purpose: Proves that a client gets only what its seat may see, that every request is answered with its request number, that one read at a time is served for each client, and that nothing is changed or broadcast.</para>
/// <para>When to use: Run it after a change to the replay requests or the session loop.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayRequestTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Holds each read of a store until the test lets it go.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a read stay in flight while a test sends a second request.</para>
    /// <para>When to use: In place of the session's store.</para>
    /// <para>Expected outcome: Reads wait for <see cref="Open"/>, and everything else goes to the inner store.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class GatedReads(IMatchStore inner) : IMatchStore
    {
        /// <summary>Completed when the reads may go on.</summary>
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Lets every read, waiting and later, go on.</summary>
        public void Open() => _gate.TrySetResult();

        /// <inheritdoc />
        public void Store(MatchState state) => inner.Store(state);

        /// <inheritdoc />
        public void Append(MatchStep recorded) => inner.Append(recorded);

        /// <inheritdoc />
        public Task WaitForRoomAsync(CancellationToken cancellationToken) => inner.WaitForRoomAsync(cancellationToken);

        /// <inheritdoc />
        public async Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken)
        {
            await _gate.Task.WaitAsync(cancellationToken);
            return await inner.ReadRecordsAsync(read, cancellationToken);
        }
    }

    /// <summary>Plays the first turn of a seated client so that the file holds turns 1 and 2.</summary>
    private static async Task<TestClient> PlayFirstTurnAsync(SessionTestHarness harness)
    {
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        SeatViewUpdate first = await client.WaitForViewAsync(_ => true);
        await client.SendAsync(new ReadyRequest(first.View.TurnNumber, OrderSet.Empty));
        await client.WaitForViewAsync(view => view.View.TurnNumber == first.View.TurnNumber + 1);
        return client;
    }

    /// <summary>Asks for the turns until the file lists the given turn.</summary>
    private static async Task<ReplayTurnsUpdate> TurnsWithAsync(TestClient client, int turn, int firstRequest)
    {
        for (int request = firstRequest; ; request++)
        {
            await client.SendAsync(new ReplayTurnsRequest(request));
            ReplayTurnsUpdate answer = await client.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == request);
            if (answer.Turns.Contains(turn) || answer.Failed || answer.Refusal is not null)
            {
                return answer;
            }

            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>A seated client's step leaves out what its seat did not see.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host cuts a step to the client's seat.</para>
    /// <para>When to use: Run it after a change to the projection of a step.</para>
    /// <para>Expected outcome: The seat sees fewer units than the file holds on that turn, the answer says it is not a view of every side, and it holds no sight lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatedStepLeavesOutWhatTheSeatDidNotSee()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HA", store: database);
        await using TestClient seated = await PlayFirstTurnAsync(harness);
        await TurnsWithAsync(seated, 2, 1);

        await seated.SendAsync(new ReplayStepRequest(50, 2));
        ReplayStepUpdate own = await seated.WaitForAsync<ReplayStepUpdate>(update => update.Request == 50);
        ReplayStep all = await database.ReadRecordsAsync(reader => ReplaySteps.Build(reader, maps.Map, 2, ReplayViewer.EverySide), TestContext.Current.CancellationToken);

        Assert.False(own.IsAllSides);
        Assert.NotNull(own.View);
        Assert.True(own.View.Own.Units.Length + own.View.OtherUnits.Length < all.View.OtherUnits.Length);
        Assert.Empty(own.Sights);
        Assert.NotNull(own.ViewBefore);
    }

    /// <summary>An observer's step shows every side.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a client that observes gets the view of every side.</para>
    /// <para>When to use: Run it after a change to the viewer of a replay request.</para>
    /// <para>Expected outcome: The answer says it shows every side and holds a view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserversStepShowsEverySide()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "AA", store: database, waitsForObserver: true);
        await using TestClient observer = await harness.ConnectClientAsync();
        await observer.SendAsync(new ObserveRequest(null));
        await TurnsWithAsync(observer, 1, 1);

        await observer.SendAsync(new ReplayStepRequest(60, 1));
        ReplayStepUpdate all = await observer.WaitForAsync<ReplayStepUpdate>(update => update.Request == 60);

        Assert.True(all.IsAllSides);
        Assert.NotNull(all.View);
        Assert.Null(all.Refusal);
    }

    /// <summary>A client with no seat gets a refusal that carries its request number.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the client's read never waits for a bare rejection.</para>
    /// <para>When to use: Run it after a change to the replay requests.</para>
    /// <para>Expected outcome: Both answers carry the number and the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AClientWithNoSeatIsRefusedWithItsRequestNumber()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HA", store: database);
        await using TestClient client = await harness.ConnectClientAsync();

        await client.SendAsync(new ReplayTurnsRequest(7));
        await client.SendAsync(new ReplayStepRequest(8, 1));
        ReplayTurnsUpdate turns = await client.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 7);
        ReplayStepUpdate step = await client.WaitForAsync<ReplayStepUpdate>(update => update.Request == 8);

        Assert.Equal("Claim a seat first.", turns.Refusal);
        Assert.Equal("Claim a seat first.", step.Refusal);
        Assert.Null(step.View);
    }

    /// <summary>A turn that was not recorded answers as failed.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a bad read still answers.</para>
    /// <para>When to use: Run it after a change to the replay requests.</para>
    /// <para>Expected outcome: A failed answer with the request number and no view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnUnknownTurnAnswersAsFailed()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HA", store: database);
        await using TestClient client = await PlayFirstTurnAsync(harness);

        await client.SendAsync(new ReplayStepRequest(3, 99));
        ReplayStepUpdate step = await client.WaitForAsync<ReplayStepUpdate>(update => update.Request == 3);

        Assert.True(step.Failed);
        Assert.Null(step.View);
        Assert.Null(step.Refusal);
    }

    /// <summary>A second request while the first is in flight waits, and a request after the answer is served.</summary>
    /// <remarks>
    /// <para>Purpose: Proves one read at a time for each client, so a client cannot queue reads on the file's writer.</para>
    /// <para>When to use: Run it after a change to the replay requests.</para>
    /// <para>Expected outcome: The second request gets the wait sentence with its number, the first is served once the read goes on, and a third is served.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASecondRequestWhileTheFirstIsInFlightIsToldToWait()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        var gated = new GatedReads(database);
        await using var harness = new SessionTestHarness(maps.Map, "HA", store: gated);
        await using TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new ReplayTurnsRequest(1));
        await client.SendAsync(new ReplayTurnsRequest(2));
        ReplayTurnsUpdate refused = await client.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 2);
        gated.Open();
        ReplayTurnsUpdate served = await client.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 1);
        await client.SendAsync(new ReplayTurnsRequest(3));
        ReplayTurnsUpdate third = await client.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 3);

        Assert.Equal("Wait for the turn that is loading.", refused.Refusal);
        Assert.Null(served.Refusal);
        Assert.Null(third.Refusal);
        Assert.False(third.Failed);
    }

    /// <summary>The answer goes only to the client that asked, and the request changes and broadcasts nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the replay is not a broadcast and leaves the match state alone.</para>
    /// <para>When to use: Run it after a change to the replay requests.</para>
    /// <para>Expected outcome: The other client holds only the answers to its own requests, and no new view, and the match state is the same object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARequestAnswersOnlyTheAskerAndChangesNothing()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "AA", store: database, waitsForObserver: true);
        await using TestClient asker = await harness.ConnectClientAsync();
        await using TestClient other = await harness.ConnectClientAsync();
        await asker.SendAsync(new ObserveRequest(null));
        await other.SendAsync(new ObserveRequest(null));
        await asker.WaitForAsync<ObserverViewUpdate>(_ => true);
        // The AI seats plan after the observers arrive, and each new readiness goes out as a view, so the count starts once both are ready.
        await other.WaitForAsync<ObserverViewUpdate>(update => update.Seats.All(seat => seat.Phase == SeatPhase.Ready));
        // The answer to a request of its own comes after every view that the session had sent this client, so the count starts with none on the way.
        await other.SendAsync(new ReplayTurnsRequest(8));
        await other.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 8);
        MatchState before = harness.Match.State;
        int viewsBefore = other.Received.Count(message => message is ObserverViewUpdate);

        await asker.SendAsync(new ReplayTurnsRequest(1));
        await asker.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 1);
        // The answer to the other client's own request arrives after anything the session sent it before, so everything earlier has arrived.
        await other.SendAsync(new ReplayTurnsRequest(9));
        await other.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 9);

        Assert.Equal([8, 9], other.Received.OfType<ReplayTurnsUpdate>().Select(update => update.Request));
        Assert.Equal(viewsBefore, other.Received.Count(message => message is ObserverViewUpdate));
        Assert.Same(before, harness.Match.State);
    }

    /// <summary>A finished match that is only shown answers with the over refusal and the request number.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a replay request never meets a bare rejection after the match is over.</para>
    /// <para>When to use: Run it after a change to the finished-match loop.</para>
    /// <para>Expected outcome: Both answers carry the number and the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinishedMatchThatIsOnlyShownAnswersWithTheOverRefusal()
    {
        var hosted = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new AgentWars.Core.Randomness.SeededRandomSources());
        MatchState ended = hosted.State with { Phase = MatchPhase.Ended, Result = new MatchResult(GameEndReason.TurnLimit, null) };
        await using var harness = new SessionTestHarness(maps.Map, "HA", loaded: ended, isLoaded: true);
        await using TestClient client = await harness.ConnectClientAsync();

        await client.SendAsync(new ReplayTurnsRequest(4));
        await client.SendAsync(new ReplayStepRequest(5, 1));
        ReplayTurnsUpdate turns = await client.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 4);
        ReplayStepUpdate step = await client.WaitForAsync<ReplayStepUpdate>(update => update.Request == 5);

        Assert.Equal("The match is over.", turns.Refusal);
        Assert.Equal("The match is over.", step.Refusal);
    }

    /// <summary>A joined seat client gets its step as an update, through the client's own pairing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the client methods, the pairing and the update kinds work against a real session.</para>
    /// <para>When to use: Run it after a change to the client or its pairing.</para>
    /// <para>Expected outcome: A turns update and a step update arrive with their request numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AJoinedClientGetsItsStepAsAnUpdate()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HA", store: database);
        await using var client = new AgentWars.Host.Clients.SeatClient(await harness.ConnectAsync());
        await client.ClaimAsync(new SeatId(1));

        await client.ReplayTurnsAsync(11);
        AgentWars.Host.Clients.ReplayTurnsArrived turns = await NextAsync<AgentWars.Host.Clients.ReplayTurnsArrived>(client);
        await client.ReplayStepAsync(12, 1);
        AgentWars.Host.Clients.ReplayStepArrived step = await NextAsync<AgentWars.Host.Clients.ReplayStepArrived>(client);

        Assert.Equal(11, turns.Answer.Request);
        Assert.Contains(1, turns.Answer.Turns);
        Assert.Equal(12, step.Answer.Request);
        Assert.NotNull(step.Answer.View);
    }

    /// <summary>Reads updates until one of the wanted kind arrives.</summary>
    private static async Task<TUpdate> NextAsync<TUpdate>(AgentWars.Host.Clients.SeatClient client)
        where TUpdate : AgentWars.Host.Clients.ClientUpdate
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(5);
        while (DateTime.UtcNow < limit)
        {
            while (client.TryRead(out AgentWars.Host.Clients.ClientUpdate? update))
            {
                if (update is TUpdate wanted)
                {
                    return wanted;
                }
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The update did not arrive.");
    }
}
