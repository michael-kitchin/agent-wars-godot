using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using System.Collections.Concurrent;
using System.Threading.Channels;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A client that a test drives by hand and that records everything it receives.</summary>
/// <remarks>
/// <para>Purpose: Lets a test send chosen requests and wait for the views it expects, without sleeping.</para>
/// <para>When to use: Made by <see cref="SessionTestHarness.ConnectClientAsync"/>.</para>
/// <para>Expected outcome: Every received message is kept in <see cref="Received"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TestClient : IAsyncDisposable
{
    /// <summary>The transport this client talks through.</summary>
    /// <remarks>
    /// <para>Purpose: Connects this client to the host.</para>
    /// <para>When to use: Sent on by tests, and read only by the receive loop.</para>
    /// <para>Expected outcome: Owned by this client and closed by its disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ITransport<ClientMessage, HostMessage> _transport;

    /// <summary>Messages not yet consumed by a wait.</summary>
    /// <remarks>
    /// <para>Purpose: Lets waits take messages in order.</para>
    /// <para>When to use: Written by the reader, read by waits.</para>
    /// <para>Expected outcome: An unbounded queue closed when the connection ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<HostMessage> _unread = Channel.CreateUnbounded<HostMessage>();

    /// <summary>The cancellation for every wait.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a fault from hanging the test run.</para>
    /// <para>When to use: By every wait and transport call.</para>
    /// <para>Expected outcome: The harness's token, cancelled at the test limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationToken _cancellationToken;

    /// <summary>The receive loop.</summary>
    /// <remarks>
    /// <para>Purpose: Lets disposal and <see cref="Closed"/> wait for the end of the connection.</para>
    /// <para>When to use: Started by the constructor.</para>
    /// <para>Expected outcome: Completes when the connection ends for any expected reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Task _reading;

    /// <summary>Starts receiving.</summary>
    /// <remarks>
    /// <para>Purpose: Begins to record messages at once, so none is missed.</para>
    /// <para>When to use: Through <see cref="SessionTestHarness.ConnectClientAsync"/>.</para>
    /// <para>Expected outcome: A running receive loop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The client's end of the connection.</param>
    /// <param name="cancellationToken">Cancels waits and the receive loop.</param>
    public TestClient(ITransport<ClientMessage, HostMessage> transport, CancellationToken cancellationToken)
    {
        _transport = transport;
        _cancellationToken = cancellationToken;
        _reading = Task.Run(ReadAllAsync, CancellationToken.None);
    }

    /// <summary>Every message received so far, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test inspect all that crossed the boundary.</para>
    /// <para>When to use: When a test checks all that was sent, not one message. It also keeps what waits have consumed.</para>
    /// <para>Expected outcome: A thread-safe queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentQueue<HostMessage> Received { get; } = new();

    /// <summary>Completes when the host closes the connection or the client is disposed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check that a client sees the end.</para>
    /// <para>When to use: With a time limit, after something that should close the connection.</para>
    /// <para>Expected outcome: A task that never throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Closed => _reading;

    /// <summary>Sends a request.</summary>
    /// <remarks>
    /// <para>Purpose: Sends any request, legal or not.</para>
    /// <para>When to use: For each step a test takes as this client.</para>
    /// <para>Expected outcome: The request is on its way. Wait for a view or a rejection to know what the host did.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <exception cref="IOException">The connection is closed. The message names the session's own end when the harness set <see cref="Explain"/>.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task SendAsync(ClientMessage request)
    {
        try
        {
            await _transport.SendAsync(request, _cancellationToken);
        }
        catch (IOException exception)
        {
            throw new IOException($"The connection was closed when {request.GetType().Name} was sent. {Explain?.Invoke()}", exception);
        }
    }

    /// <summary>Says what the session behind this client is doing, for the message of a closed connection.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a failed test whether the session died with an exception, still runs, or ended, so a closed connection is not blamed on the test.</para>
    /// <para>When to use: Set by a harness that owns the session. Leave it empty for a client with no session to ask.</para>
    /// <para>Expected outcome: A sentence that is added to the failure of a send or a wait on a closed connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<string>? Explain { get; set; }

    /// <summary>Waits for the next message of a type that satisfies a condition.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces sleeping: it returns when the host has said what the test expects.</para>
    /// <para>When to use: For a rejection or the end of the match. Use <see cref="WaitForViewAsync"/> for views.</para>
    /// <para>Expected outcome: The first unread message that matches. Every unread message before it is consumed.</para>
    /// </remarks>
    /// <typeparam name="TMessage">The kind of message to wait for.</typeparam>
    /// <param name="condition">The condition to satisfy.</param>
    /// <exception cref="InvalidOperationException">The connection closed before a match.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TMessage> WaitForAsync<TMessage>(Func<TMessage, bool> condition)
        where TMessage : HostMessage
    {
        while (await _unread.Reader.WaitToReadAsync(_cancellationToken))
        {
            if (_unread.Reader.TryRead(out HostMessage? message) && message is TMessage match && condition(match))
            {
                return match;
            }
        }

        throw new InvalidOperationException($"The connection closed before the expected message. {Explain?.Invoke()}");
    }

    /// <summary>Waits until a message that satisfies a condition has arrived, wherever a wait has read to.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for a message that may have come before or after a view that it already waited for, without consuming anything.</para>
    /// <para>When to use: Before a test reads <see cref="Received"/> as a whole.</para>
    /// <para>Expected outcome: Returns when <see cref="Received"/> holds a match.</para>
    /// </remarks>
    /// <param name="condition">The condition to satisfy.</param>
    /// <exception cref="InvalidOperationException">The connection closed before a match.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task WaitUntilReceivedAsync(Func<HostMessage, bool> condition)
    {
        while (!Received.Any(condition))
        {
            if (_reading.IsCompleted)
            {
                throw new InvalidOperationException("The connection closed before the expected message.");
            }

            await Task.Delay(1, _cancellationToken);
        }
    }

    /// <summary>Waits for a view that satisfies a condition.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for the host to show what a test expects.</para>
    /// <para>When to use: After a request whose effect every player can see.</para>
    /// <para>Expected outcome: The first unread view that matches. Every unread message before it is consumed.</para>
    /// </remarks>
    /// <param name="condition">The condition to satisfy.</param>
    /// <exception cref="InvalidOperationException">The connection closed before a match.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public Task<SeatViewUpdate> WaitForViewAsync(Func<SeatViewUpdate, bool> condition) => WaitForAsync(condition);

    /// <summary>Waits until the host has handled everything this client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: A second claim by a seated client is always rejected, and the host handles requests in order, so the rejection shows that earlier requests are done.</para>
    /// <para>When to use: Before and after the step a test watches.</para>
    /// <para>Expected outcome: The rejection has arrived.</para>
    /// </remarks>
    /// <param name="seat">A seat that the client cannot claim, because it holds a seat or this one is taken.</param>
    /// <exception cref="InvalidOperationException">The connection closed before the rejection.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task BarrierAsync(int seat = 1)
    {
        await SendAsync(new ClaimSeatRequest(new SeatId(seat)));
        await WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>Readies with no orders on every new turn until the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Finishes a match whose interesting part is over.</para>
    /// <para>When to use: As the last step of a test for this client. It may ready twice for a turn the test already readied, which is harmless.</para>
    /// <para>Expected outcome: The final message.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The connection closed before the match ended.</exception>
    /// <exception cref="IOException">The connection closed during a send.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<MatchEnded> PlayToEndAsync()
    {
        int lastTurn = 0;
        while (true)
        {
            HostMessage message = await WaitForAsync<HostMessage>(_ => true);
            switch (message)
            {
                case MatchEnded ended:
                    return ended;
                case SeatViewUpdate update when update.View.TurnNumber > lastTurn:
                    lastTurn = update.View.TurnNumber;
                    await SendAsync(new ReadyRequest(lastTurn, OrderSet.Empty));
                    break;
            }
        }
    }

    /// <summary>Closes the connection and waits for the receive loop.</summary>
    /// <remarks>
    /// <para>Purpose: Simulates a client that drops.</para>
    /// <para>When to use: When a test wants the client to drop.</para>
    /// <para>Expected outcome: Both directions are closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _transport.DisposeAsync();
        await _reading;
    }

    /// <summary>Reads messages until the connection ends.</summary>
    /// <remarks>
    /// <para>Purpose: Records and queues everything the host sends, except pings, which it answers with a pong as a real client does.</para>
    /// <para>When to use: Once, from the constructor.</para>
    /// <para>Expected outcome: The queue is completed at the end, so waits fail instead of hanging.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task ReadAllAsync()
    {
        try
        {
            while (await _transport.ReceiveAsync(_cancellationToken) is { } message)
            {
                if (message is HostPing ping)
                {
                    // A real client answers from its read loop, and a test that moves the clock fast would otherwise lose its connection to the heartbeat.
                    await _transport.SendAsync(new ClientPong(ping.Sequence), _cancellationToken);
                    continue;
                }

                Received.Enqueue(message);
                await _unread.Writer.WriteAsync(message, CancellationToken.None);
            }
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or OperationCanceledException or System.Net.Sockets.SocketException)
        {
            // A closed or cancelled connection ends the loop, which is what the tests expect.
        }
        finally
        {
            _unread.Writer.TryComplete();
        }
    }
}
