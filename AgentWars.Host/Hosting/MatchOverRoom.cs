using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>Where the connections wait between two matches of a hosted game.</summary>
/// <remarks>
/// <para>Purpose: After a match that ended by its own rules, the players stay connected, because the host may open a lobby for another match. Until then every request is answered with "The match is over.", a drop is noted, and a ping is answered by the connection itself.</para>
/// <para>When to use: One for each match that ended. The hosted game fills it from the finished session and empties it into the next lobby, or closes it.</para>
/// <para>Expected outcome: The connections stay open, and nothing of any match reaches them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="time">The clock of the connections' limits.</param>
internal sealed class MatchOverRoom(TimeProvider time) : IClientSink, IDisposable
{
    /// <summary>The sentence that every request is answered with.</summary>
    internal const string Sentence = "The match is over.";

    /// <summary>The queue that the connections post to.</summary>
    private readonly SessionQueue _queue = new();

    /// <summary>The connections that wait here.</summary>
    private readonly List<ClientConnection> _clients = [];

    /// <summary>Ends the loop.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The loop.</summary>
    private Task _loop = Task.CompletedTask;

    /// <summary>The queue that connections move into.</summary>
    internal SessionQueue Queue => _queue;

    /// <summary>Starts the loop.</summary>
    /// <remarks>
    /// <para>Purpose: Handles the events of the waiting connections one at a time.</para>
    /// <para>When to use: Once, when the room is made.</para>
    /// <para>Expected outcome: The loop runs until <see cref="StopAsync"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Start() => _loop = Task.Run(RunAsync);

    /// <summary>Takes a connection from the session that ended.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the connection into the room without losing a drop.</para>
    /// <para>When to use: By the hosted game, for each connection that the session hands back.</para>
    /// <para>Expected outcome: The connection posts to this room from now on.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="client">The connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    public async Task AdoptAsync(ClientConnection client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        await QueueHandover.AdoptAsync(_queue, client, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        bool attached = false;
        try
        {
            attached = await TryAttachAsync(transport, cancellationToken, local, playerId).ConfigureAwait(false);
        }
        finally
        {
            if (!attached)
            {
                await transport.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        var client = new ClientConnection(transport, _queue, time) { IsLocal = local, PlayerId = playerId };
        return await _queue.TryPostAsync(new ClientAttached(client), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Stops the loop and gives the connections back.</summary>
    /// <remarks>
    /// <para>Purpose: The next lobby takes the connections that are still open. A connection whose drop was waiting is dead and is disposed here.</para>
    /// <para>When to use: When the host opens the next lobby.</para>
    /// <para>Expected outcome: The queue is closed and the live connections are returned, not disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task<IReadOnlyList<ClientConnection>> StopAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        await _loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        var gone = new HashSet<ClientConnection>();
        foreach (SessionEvent pending in _queue.CompleteAndDrain())
        {
            switch (pending)
            {
                case ClientAttached attached:
                    _clients.Add(attached.Client);
                    attached.Client.Start();
                    break;
                case ClientDropped dropped:
                    gone.Add(dropped.Client);
                    break;
                case RequestReceived { Request: LeaveRequest } left:
                    gone.Add(left.Client);
                    left.Client.Handled(left);
                    break;
                case RequestReceived ignored:
                    ignored.Client.Handled(ignored);
                    break;
            }
        }

        foreach (ClientConnection dead in gone.Where(_clients.Remove))
        {
            await dead.DisposeAsync().ConfigureAwait(false);
        }

        return [.. _clients];
    }

    /// <summary>Says goodbye to every waiting connection and closes it.</summary>
    /// <remarks>
    /// <para>Purpose: A host that stops must not leave a client waiting.</para>
    /// <para>When to use: When the hosted game closes while the connections wait here.</para>
    /// <para>Expected outcome: The goodbye is out or two seconds have passed, and every connection is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">Why the host ends the connections.</param>
    public async Task CloseAsync(GoodbyeReason reason)
    {
        IReadOnlyList<ClientConnection> clients = await StopAsync().ConfigureAwait(false);
        using var leaving = new CancellationTokenSource();
        await leaving.CancelAsync().ConfigureAwait(false);
        var goodbye = new Goodbye(reason);
        await Task.WhenAll(clients.Select(async client =>
        {
            client.Send(goodbye);
            await client.FlushAsync(time, leaving.Token).ConfigureAwait(false);
            await client.DisposeAsync().ConfigureAwait(false);
        })).ConfigureAwait(false);
    }

    /// <summary>Releases the room's token source.</summary>
    /// <remarks>
    /// <para>Purpose: The loop's stop signal is the only thing that the room owns.</para>
    /// <para>When to use: After <see cref="StopAsync"/> or <see cref="CloseAsync"/>.</para>
    /// <para>Expected outcome: Nothing is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _stop.Dispose();

    /// <summary>Handles the events of the waiting connections.</summary>
    private async Task RunAsync()
    {
        try
        {
            while (true)
            {
                SessionEvent next = await _queue.ReadAsync(_stop.Token).ConfigureAwait(false);
                switch (next)
                {
                    case ClientAttached attached:
                        _clients.Add(attached.Client);
                        attached.Client.Start();
                        break;
                    case ClientDropped dropped:
                        await DropAsync(dropped.Client).ConfigureAwait(false);
                        break;
                    case RequestReceived { Request: LeaveRequest } left:
                        await DropAsync(left.Client).ConfigureAwait(false);
                        left.Client.Handled(left);
                        break;
                    case RequestReceived received:
                        received.Client.Send(new RequestRejected(RejectionReason.MatchOver, Sentence));
                        received.Client.Handled(received);
                        break;
                    default:
                        GameLog.Trace("The room ignored a {0}", next.GetType().Name);
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            GameLog.Debug("The room that waits after a match stopped");
        }
    }

    /// <summary>Lets go of a connection that left or dropped.</summary>
    /// <param name="client">The connection.</param>
    private async Task DropAsync(ClientConnection client)
    {
        if (_clients.Remove(client))
        {
            await client.DisposeAsync().ConfigureAwait(false);
        }
    }
}
