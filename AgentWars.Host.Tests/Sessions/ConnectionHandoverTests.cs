using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that a drop is never lost while a connection moves from one session's queue to the next.</summary>
/// <remarks>
/// <para>Purpose: A hosted game closes the lobby's queue and opens the match's, and a player's connection may drop at any moment of that change. A lost drop leaves a seat that nobody plays, so each moment is tried on the route and the handover directly, with no hook in the product.</para>
/// <para>When to use: Run them after a change to <see cref="ConnectionRoute"/>, <see cref="QueueHandover"/> or <see cref="SessionQueue"/>.</para>
/// <para>Expected outcome: Each drop reaches exactly one session, which is the one that holds the connection when the drop is told.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConnectionHandoverTests : IAsyncDisposable
{
    /// <summary>The most events a queue holds, which this test fills on purpose.</summary>
    private const int QueueCapacity = 1024;

    /// <summary>The time that a wait may take before the test calls it a hang.</summary>
    private static readonly TimeSpan HangLimit = TimeSpan.FromMinutes(2);

    /// <summary>The connection whose events move.</summary>
    private readonly ClientConnection _owner;

    /// <summary>The far end of the connection, which stays open until the test ends.</summary>
    private readonly InProcessConnection _link = InProcessConnection.Create();

    /// <summary>Makes a connection that is not started, so only the route posts for it.</summary>
    public ConnectionHandoverTests() => _owner = new ClientConnection(_link.HostEnd, new SessionQueue());

    /// <summary>The started connections that no test stopped yet.</summary>
    private readonly List<ClientConnection> _live = [];

    /// <summary>Frees what the test made.</summary>
    public async ValueTask DisposeAsync()
    {
        await _owner.DisposeAsync();
        foreach (ClientConnection connection in _live)
        {
            await connection.DisposeAsync();
        }

        await _link.ClientEnd.DisposeAsync();
    }

    /// <summary>Disposes a started connection, which waits for its reader and so for the drop that the reader posts.</summary>
    private async Task StopAsync(ClientConnection connection)
    {
        _live.Remove(connection);
        await connection.DisposeAsync();
    }

    /// <summary>Closes a queue and gives back what it held.</summary>
    private static List<SessionEvent> Close(SessionQueue queue) => queue.CompleteAndDrain().ToList();

    /// <summary>Fills a queue with events of another kind, so that the next writer waits.</summary>
    private static void Fill(SessionQueue queue, ClientConnection filler)
    {
        for (int index = 0; index < QueueCapacity; index++)
        {
            Assert.True(queue.TryPostNow(new ClientAttached(filler)));
        }
    }

    /// <summary>Reads the next event of a queue.</summary>
    private static async Task<SessionEvent> NextAsync(SessionQueue queue)
    {
        using var limit = new CancellationTokenSource(HangLimit);
        return await queue.ReadAsync(limit.Token);
    }

    /// <summary>A drop that a closed first queue refuses is told to the queue that takes over, once.</summary>
    [Fact]
    public async Task ADropBeforeTheMoveIsToldToTheNextQueueOnce()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        var route = new ConnectionRoute(_ => Task.CompletedTask);
        route.Use(first);
        Assert.Empty(Close(first));

        Assert.False(await route.PostAsync(_owner, new ClientDropped(_owner)));
        route.Retarget(_owner, second);

        Assert.Equal(new ClientDropped(_owner), await NextAsync(second));
        Assert.Empty(Close(second));
    }

    /// <summary>A drop that arrives after the move goes straight to the new queue, and the old one's refusal leaves nothing behind.</summary>
    [Fact]
    public async Task ADropAfterTheMoveReachesOnlyTheNextQueue()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        var route = new ConnectionRoute(_ => Task.CompletedTask);
        route.Use(first);
        Assert.Empty(Close(first));
        route.Retarget(_owner, second);

        Assert.True(await route.PostAsync(_owner, new ClientDropped(_owner)));

        Assert.Equal(new ClientDropped(_owner), await NextAsync(second));
        Assert.Empty(Close(second));
    }

    /// <summary>A drop that is posted before, and one after, the move to a third queue each reach exactly one queue.</summary>
    [Fact]
    public async Task EveryMoveOfARouteTellsAPendingDropToItsOwnQueueOnly()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        var third = new SessionQueue();
        var route = new ConnectionRoute(_ => Task.CompletedTask);
        route.Use(first);
        Assert.Empty(Close(first));
        Assert.False(await route.PostAsync(_owner, new ClientDropped(_owner)));
        route.Retarget(_owner, second);
        Assert.Equal(new ClientDropped(_owner), await NextAsync(second));

        // A second move must not tell the third queue about a drop that the second one already got.
        Assert.Empty(Close(second));
        route.Retarget(_owner, third);

        Assert.Empty(Close(third));
    }

    /// <summary>A request that is not a drop is dropped with a trace and is never kept for the next queue.</summary>
    [Fact]
    public async Task AnOtherEventThatAClosedQueueRefusesIsNotKeptForTheNextOne()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        var route = new ConnectionRoute(_ => Task.CompletedTask);
        route.Use(first);
        Assert.Empty(Close(first));

        Assert.False(await route.PostAsync(_owner, new ClientAttached(_owner)));
        route.Retarget(_owner, second);

        Assert.Empty(Close(second));
    }

    /// <summary>A drop that waits on a full queue is refused when that queue closes, and then goes to the next one once.</summary>
    [Fact]
    public async Task ADropThatWaitsOnAFullQueueIsToldToTheNextQueueWhenItCloses()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        var route = new ConnectionRoute(_ => Task.CompletedTask);
        route.Use(first);
        Fill(first, _owner);
        Task<bool> waiting = route.PostAsync(_owner, new ClientDropped(_owner));
        Assert.False(waiting.IsCompleted);

        // The session of the first queue ends with the drop still waiting for room.
        Assert.Equal(QueueCapacity, Close(first).Count);
        Assert.False(await waiting.WaitAsync(HangLimit, TestContext.Current.CancellationToken));
        route.Retarget(_owner, second);

        Assert.Equal(new ClientDropped(_owner), await NextAsync(second));
        Assert.Empty(Close(second));
    }

    /// <summary>A drop that waits on a full queue goes in when the session reads and makes room, and nothing is told twice.</summary>
    [Fact]
    public async Task ADropThatWaitsOnAFullQueueIsQueuedWhenRoomComes()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        var route = new ConnectionRoute(_ => Task.CompletedTask);
        route.Use(first);
        Fill(first, _owner);
        Task<bool> waiting = route.PostAsync(_owner, new ClientDropped(_owner));
        Assert.False(waiting.IsCompleted);

        await NextAsync(first);

        Assert.True(await waiting.WaitAsync(HangLimit, TestContext.Current.CancellationToken));
        route.Retarget(_owner, second);
        Assert.Empty(Close(second));
        Assert.Equal(1, Close(first).Count(queued => queued is ClientDropped));
    }

    /// <summary>A started connection whose first queue closed before the connection dropped tells its drop to the next queue, after the attach.</summary>
    [Fact]
    public async Task ADropBeforeTheHandoverFollowsTheAttachInTheNextQueue()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        ClientConnection owner = Started(first);
        Assert.Empty(Close(first));
        await _link.ClientEnd.DisposeAsync();
        await StopAsync(owner);

        Assert.True(await QueueHandover.AdoptAsync(second, owner, TestContext.Current.CancellationToken));

        Assert.IsType<ClientAttached>(await NextAsync(second));
        Assert.Equal(new ClientDropped(owner), await NextAsync(second));
        Assert.Empty(Close(second));
    }

    /// <summary>A drop after the handover goes to the new queue directly, once, and the old queue sees nothing.</summary>
    [Fact]
    public async Task ADropAfterTheHandoverReachesOnlyTheNewQueue()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        ClientConnection owner = Started(first);
        Assert.True(await QueueHandover.AdoptAsync(second, owner, TestContext.Current.CancellationToken));

        await _link.ClientEnd.DisposeAsync();

        Assert.IsType<ClientAttached>(await NextAsync(second));
        Assert.Equal(new ClientDropped(owner), await NextAsync(second));
        Assert.Empty(Close(first));
        Assert.Empty(Close(second));
    }

    /// <summary>A drop that comes while the handover waits on a full new queue follows the attach and is not lost.</summary>
    [Fact]
    public async Task ADropWhileTheHandoverWaitsOnAFullNewQueueFollowsTheAttach()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        ClientConnection owner = Started(first);
        Assert.Empty(Close(first));
        Fill(second, owner);
        Task<bool> moving = QueueHandover.AdoptAsync(second, owner, TestContext.Current.CancellationToken);
        Assert.False(moving.IsCompleted);

        // The drop arrives before the route moved, so the closed old queue refuses it.
        await _link.ClientEnd.DisposeAsync();
        await StopAsync(owner);
        for (int index = 0; index < QueueCapacity; index++)
        {
            await NextAsync(second);
        }

        Assert.True(await moving.WaitAsync(HangLimit, TestContext.Current.CancellationToken));
        Assert.IsType<ClientAttached>(await NextAsync(second));
        Assert.Equal(new ClientDropped(owner), await NextAsync(second));
        Assert.Empty(Close(second));
    }

    /// <summary>A drop that waits for room in the old queue, which then closes, reaches the new queue once.</summary>
    [Fact]
    public async Task ADropThatWaitsOnTheFullOldQueueReachesTheNewQueueOnceWhateverTheOrder()
    {
        var first = new SessionQueue();
        var second = new SessionQueue();
        ClientConnection owner = Started(first);
        Fill(first, owner);
        await _link.ClientEnd.DisposeAsync();

        // The reader's drop waits on the full queue. Whether it is refused first or the route moves first, one drop must arrive.
        Assert.Equal(QueueCapacity, Close(first).Count);
        Assert.True(await QueueHandover.AdoptAsync(second, owner, TestContext.Current.CancellationToken));

        Assert.IsType<ClientAttached>(await NextAsync(second));
        Assert.Equal(new ClientDropped(owner), await NextAsync(second));
        await StopAsync(owner);
        Assert.Empty(Close(second));
    }

    /// <summary>A handover to a queue that is already closed leaves the connection where it was, and a later try still gets the drop.</summary>
    [Fact]
    public async Task AHandoverToAClosedQueueKeepsTheDropForTheNextTry()
    {
        var first = new SessionQueue();
        var closed = new SessionQueue();
        var third = new SessionQueue();
        ClientConnection owner = Started(first);
        Assert.Empty(Close(first));
        Assert.Empty(Close(closed));

        Assert.False(await QueueHandover.AdoptAsync(closed, owner, TestContext.Current.CancellationToken));
        await _link.ClientEnd.DisposeAsync();
        await StopAsync(owner);
        Assert.True(await QueueHandover.AdoptAsync(third, owner, TestContext.Current.CancellationToken));

        Assert.IsType<ClientAttached>(await NextAsync(third));
        Assert.Equal(new ClientDropped(owner), await NextAsync(third));
        Assert.Empty(Close(third));
    }

    /// <summary>Makes a connection that reads from the link and posts to a queue.</summary>
    private ClientConnection Started(SessionQueue queue)
    {
        var connection = new ClientConnection(_link.HostEnd, queue);
        connection.Start();
        _live.Add(connection);
        return connection;
    }
}
