using System.Collections.Concurrent;
using System.Threading.Channels;
using AgentWars.Core.Orders;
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
    /// <para>Purpose: Sends requests and receives messages.</para>
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: The client's end.</para>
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
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: The harness's timeout token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationToken _cancellationToken;

    /// <summary>The receive loop.</summary>
    /// <remarks>
    /// <para>Purpose: Lets disposal and close checks wait for the end of the connection.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Task _reading;

    /// <summary>Starts receiving.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a client ready for a test.</para>
    /// <para>When to use: Called by the harness.</para>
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
    /// <para>When to use: Read after the match.</para>
    /// <para>Expected outcome: A thread-safe queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentQueue<HostMessage> Received { get; } = new();

    /// <summary>Completes when the host closes the connection or the client is disposed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check that a client sees the end.</para>
    /// <para>When to use: Awaited by tests.</para>
    /// <para>Expected outcome: A task that never throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Closed => _reading;

    /// <summary>Sends a request.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test act as a client.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The request reaches the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    public Task SendAsync(ClientMessage request) => _transport.SendAsync(request, _cancellationToken);

    /// <summary>Waits for the next message of a type that satisfies a condition.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces sleeping: it returns when the host has said what the test expects.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The matching message, with earlier ones consumed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="TMessage">The kind of message to wait for.</typeparam>
    /// <param name="condition">The condition to satisfy.</param>
    /// <exception cref="InvalidOperationException">The connection closed before a match.</exception>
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

        throw new InvalidOperationException("The connection closed before the expected message.");
    }

    /// <summary>Waits for a view that satisfies a condition.</summary>
    /// <remarks>
    /// <para>Purpose: The common wait of the session tests.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The matching view update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="condition">The condition to satisfy.</param>
    public Task<SeatViewUpdate> WaitForViewAsync(Func<SeatViewUpdate, bool> condition) => WaitForAsync(condition);

    /// <summary>Readies with no orders on every new turn until the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test hand a seat over to a simple player.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The final message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
                    await SendAsync(new ReadyRequest(lastTurn, []));
                    break;
            }
        }
    }

    /// <summary>Closes the connection and waits for the receive loop.</summary>
    /// <remarks>
    /// <para>Purpose: Simulates a client that drops.</para>
    /// <para>When to use: Called by tests and at cleanup.</para>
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
    /// <para>Purpose: Records and queues everything the host sends.</para>
    /// <para>When to use: Run by the constructor.</para>
    /// <para>Expected outcome: The queue is completed at the end, so waits fail instead of hanging.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task ReadAllAsync()
    {
        try
        {
            while (await _transport.ReceiveAsync(_cancellationToken) is { } message)
            {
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
