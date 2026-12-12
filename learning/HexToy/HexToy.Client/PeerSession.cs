using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>Connects this copy of the toy to another and exchanges one ready message.</summary>
/// <remarks>
/// <para>Purpose: Joins the loopback link to the interface without blocking it. All network work runs in <c>Task.Run</c>, and every result returns through <c>CallDeferred</c> by way of a <see cref="MainThreadGate"/>, so nothing depends on Godot's synchronization context.</para>
/// <para>When to use: It is a child of the main scene; call <see cref="Start"/> once with the parsed launch options.</para>
/// <para>Expected outcome: A host accepts one peer, a joiner connects to it, each sends one ready message and then reads until the other side closes.</para>
/// </remarks>
public sealed partial class PeerSession : Node
{
    /// <summary>How long a joining copy keeps trying, so either copy may start first.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the wait when no host ever starts.</para>
    /// <para>When to use: When a joining copy connects.</para>
    /// <para>Expected outcome: A message that no host was found, after 30 seconds without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Carries the worker's results to the main thread until this node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a network task that is still stopping from calling the engine during shutdown.</para>
    /// <para>When to use: For every result the worker reports.</para>
    /// <para>Expected outcome: Closed by <c>_ExitTree</c> and open before that.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MainThreadGate _mainThread = new();

    /// <summary>Cancels the network task; null when no task is running.</summary>
    /// <remarks>
    /// <para>Purpose: Lets closing the scene stop the network task.</para>
    /// <para>When to use: Only on the main thread.</para>
    /// <para>Expected outcome: Not null exactly while a network task may be running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CancellationTokenSource? _cancellation;

    /// <summary>Raised on the main thread whenever the peer status text changes.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the status to the main script through a plain C# event.</para>
    /// <para>When to use: Subscribe with <c>+=</c> before <see cref="Start"/>.</para>
    /// <para>Expected outcome: Short texts such as waiting, connected, disconnected or failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? StatusChanged;

    /// <summary>Starts the session in the chosen role.</summary>
    /// <remarks>
    /// <para>Purpose: Plays alone without opening a socket, or starts the host or join task.</para>
    /// <para>When to use: Once, after the status event is subscribed.</para>
    /// <para>Expected outcome: A status text now, and more as the link progresses.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The options are null.</exception>
    /// <exception cref="InvalidOperationException">A host or join session is still running.</exception>
    public void Start(LaunchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (_cancellation is not null)
        {
            throw new InvalidOperationException("A host or join session is still running.");
        }

        if (options.Role == PeerRole.Solo)
        {
            Publish("Playing alone");
            return;
        }

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        Publish(options.Role == PeerRole.Host
            ? $"Hosting on port {options.Port}"
            : $"Joining port {options.Port}");
        _ = Task.Run(() => RunAsync(options, cancellation));
    }

    public override void _ExitTree()
    {
        // Close first, so the cancelled task cannot call the engine while it shuts down.
        _mainThread.Close();

        // Cancelling also ends a waiting accept, connect or read.
        _cancellation?.Cancel();
    }

    /// <summary>Runs the whole exchange on a worker thread.</summary>
    /// <remarks>
    /// <para>Purpose: Connects, sends one ready message, then reads until the other side closes. A reset connection counts as a disconnection, a joiner that finds no host logs how to start one, cancellation on exit is silent, and any other exception is logged and shown as a failure.</para>
    /// <para>When to use: Only from the task started by <see cref="Start"/>.</para>
    /// <para>Expected outcome: Status and log calls are queued for the main thread, and the cancellation source is disposed on the main thread at the end. Once the node has left the tree they are dropped, and the garbage collector takes the source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task RunAsync(LaunchOptions options, CancellationTokenSource cancellation)
    {
        CancellationToken token = cancellation.Token;
        try
        {
            using PeerLink link = await OpenLinkAsync(options, token).ConfigureAwait(false);
            _mainThread.Post(() => Publish($"Connected as {options.Role}"));
            await link.SendAsync(new PeerMessage { Kind = PeerMessageKind.Ready, Sender = options.Role }, token).ConfigureAwait(false);
            while (await link.ReceiveAsync(token).ConfigureAwait(false) is { } message)
            {
                _mainThread.Post(() => OnMessage(message));
            }

            _mainThread.Post(() => Publish("Peer disconnected"));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The scene is closing; nothing more to report.
        }
        catch (TimeoutException)
        {
            // Only a joiner times out, and the cure is to start a host, so a stack trace would not help.
            _mainThread.Post(() =>
            {
                ToyLog.Info($"No host found on port {options.Port}. Start a copy with --role=host, then restart this one.");
                Publish($"No host found on port {options.Port}");
            });
        }
        catch (IOException exception)
        {
            _mainThread.Post(() =>
            {
                ToyLog.Info($"Peer connection ended: {exception.Message}");
                Publish("Peer disconnected");
            });
        }
        catch (Exception exception)
        {
            _mainThread.Post(() =>
            {
                ToyLog.Error("Peer session failed", exception);
                Publish("Peer failed, see the log");
            });
        }
        finally
        {
            _mainThread.Post(() =>
            {
                cancellation.Dispose();
                if (ReferenceEquals(_cancellation, cancellation))
                {
                    _cancellation = null;
                }
            });
        }
    }

    /// <summary>Opens the link for the chosen role.</summary>
    /// <remarks>
    /// <para>Purpose: A host listens and accepts one peer; a joiner connects with a 30-second timeout.</para>
    /// <para>When to use: Only from <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: A link the caller must dispose.</para>
    /// </remarks>
    /// <exception cref="TimeoutException">A joiner found no host in time.</exception>
    /// <exception cref="System.Net.Sockets.SocketException">A host could not open its port, for example because it is in use.</exception>
    private static async Task<PeerLink> OpenLinkAsync(LaunchOptions options, CancellationToken token)
    {
        if (options.Role == PeerRole.Host)
        {
            using var listener = new PeerListener(options.Port);
            return await listener.AcceptAsync(token).ConfigureAwait(false);
        }

        return await PeerLink.ConnectAsync(options.Port, JoinTimeout, token).ConfigureAwait(false);
    }

    /// <summary>Logs and shows a message from the other copy.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the line that proves the exchange between two copies worked, naming the sender.</para>
    /// <para>When to use: As a deferred call from the worker.</para>
    /// <para>Expected outcome: <c>HexToy peer ready: Host</c> or <c>HexToy peer ready: Join</c> for a ready message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnMessage(PeerMessage message)
    {
        if (message.Kind == PeerMessageKind.Ready)
        {
            ToyLog.Info($"HexToy peer ready: {message.Sender}");
            Publish($"Peer ready: {message.Sender}");
        }
    }

    /// <summary>Raises <see cref="StatusChanged"/> if this node is still alive.</summary>
    /// <remarks>
    /// <para>Purpose: Skips the event for a node that was freed while a deferred call waited.</para>
    /// <para>When to use: On the main thread only.</para>
    /// <para>Expected outcome: Every subscriber receives the text, or nobody does after the node is freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Publish(string text)
    {
        if (IsInstanceValid(this))
        {
            StatusChanged?.Invoke(text);
        }
    }
}
