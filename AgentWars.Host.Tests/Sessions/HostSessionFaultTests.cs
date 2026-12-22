using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests of a session that fails in the middle of its loop.</summary>
/// <remarks>
/// <para>Purpose: Proves that a fault in the session's loop is logged once and marked, that the clients read the goodbye that says an error on the host ended the match, and that the match file keeps its last stored state.</para>
/// <para>When to use: Run them after a change to the session's loop, its closing or the goodbye reasons.</para>
/// <para>Expected outcome: Each test passes. The fault comes from a store that throws from its wait for room, so the session's own code is untouched.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class HostSessionFaultTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A fault in the loop sends hostFailed and leaves the file at the opening state of the match.</summary>
    [Fact]
    public async Task AFaultSendsHostFailedAndLeavesTheFileAtItsLastKeptState()
    {
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        var store = new FaultingStore(database);
        await using (var harness = new SessionTestHarness(maps.Map, "HH", store: store))
        {
            TestClient client = await harness.ConnectClientAsync();

            store.Release();
            InvalidOperationException fault = await Assert.ThrowsAsync<InvalidOperationException>(() => harness.Running);
            Goodbye goodbye = await client.WaitForAsync<Goodbye>(_ => true);
            await client.DisposeAsync();

            Assert.Equal("A test fault", fault.Message);
            Assert.True(LoggedFaults.IsMarked(fault));
            Assert.Equal(GoodbyeReason.HostFailed, goodbye.Reason);
        }

        await database.DisposeAsync();
        string file = Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
        Assert.Equal(1, MatchStateReader.Read(file, maps.Map).TurnNumber);
    }

    /// <summary>A store that passes everything to a real database and throws from its first wait for room, once the test lets it.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the session fail inside its loop at a moment the test chooses.</para>
    /// <para>When to use: Call <see cref="Release"/> after the client is connected.</para>
    /// <para>Expected outcome: The first wait throws <see cref="InvalidOperationException"/> after the release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The real database.</param>
    private sealed class FaultingStore(MatchDatabase inner) : IMatchStore
    {
        /// <summary>Opens the wait.</summary>
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Lets the first wait fail.</summary>
        public void Release() => _released.TrySetResult();

        /// <inheritdoc />
        public void Store(MatchState state) => inner.Store(state);

        /// <inheritdoc />
        public void Append(MatchStep recorded) => inner.Append(recorded);

        /// <inheritdoc />
        public async Task WaitForRoomAsync(CancellationToken cancellationToken)
        {
            await _released.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            throw new InvalidOperationException("A test fault");
        }

        /// <inheritdoc />
        public Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken) => inner.ReadRecordsAsync(read, cancellationToken);
    }
}
