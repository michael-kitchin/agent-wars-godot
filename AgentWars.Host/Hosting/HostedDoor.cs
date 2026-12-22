using AgentWars.Core.Logging;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>The door of a hosted game: the listener, and the certificate that stays for the whole run.</summary>
/// <remarks>
/// <para>Purpose: Opens and closes the listener without touching the players who are connected. The certificate is made when the door first opens and kept until the game closes, so a player who comes back after the door was closed sees the same fingerprint.</para>
/// <para>When to use: One for each hosted game.</para>
/// <para>Expected outcome: At most one listener at a time. A listener that breaks closes the door and says so, and the match goes on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="gate">The gate that admits signed-in connections.</param>
/// <param name="secrets">The password of the run.</param>
/// <param name="sink">Takes each admitted connection.</param>
internal sealed class HostedDoor(ConnectionGate gate, SignInSecrets secrets, IClientSink sink) : IDisposable
{
    /// <summary>Guards the fields below.</summary>
    private readonly object _lock = new();

    /// <summary>Serialises opening and closing.</summary>
    private readonly SemaphoreSlim _change = new(1, 1);

    /// <summary>The certificate of the run, or null before the first opening.</summary>
    private HostCertificate? _certificate;

    /// <summary>The listener, or null while the door is closed.</summary>
    private SocketListener? _listener;

    /// <summary>Stops the accept loop of the current listener.</summary>
    private CancellationTokenSource? _stop;

    /// <summary>The accept loop of the current listener.</summary>
    private Task _accepting = Task.CompletedTask;

    /// <summary>Called with true when the door opened and with false when it closed, and with the reason that a listener broke.</summary>
    public Action<bool, bool>? Changed { get; set; }

    /// <summary>Whether the listener is open.</summary>
    public bool IsOpen
    {
        get
        {
            lock (_lock)
            {
                return _listener is not null;
            }
        }
    }

    /// <summary>The port that the listener holds, or 0 while the door is closed.</summary>
    public int Port
    {
        get
        {
            lock (_lock)
            {
                return _listener?.Port ?? 0;
            }
        }
    }

    /// <summary>Opens the door.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the listener and accepts connections on it. The password is stretched once, with a new salt, and applies to the sign-ins that follow.</para>
    /// <para>When to use: When the host presses Open to players, and by the host program.</para>
    /// <para>Expected outcome: The port that the listener holds. A port of 0 takes a free one.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the door is open, and <see cref="System.Net.Sockets.SocketException"/> when the port cannot be opened. The door stays closed.</para>
    /// </remarks>
    /// <param name="port">The port, or 0 for a free one.</param>
    /// <param name="password">The password, or null for none.</param>
    /// <param name="scope">Whether to listen on this computer or on every network.</param>
    public async Task<int> OpenAsync(int port, string? password, ListenScope scope)
    {
        await _change.WaitAsync().ConfigureAwait(false);
        try
        {
            if (IsOpen)
            {
                throw new InvalidOperationException("The door is already open.");
            }

            var listener = new SocketListener(port, scope);
            HostCertificate certificate;
            try
            {
                await Task.Run(() => secrets.SetPassword(password)).ConfigureAwait(false);
                certificate = _certificate ??= HostCertificate.Create(TimeProvider.System);
            }
            catch
            {
                listener.Dispose();
                throw;
            }

            var stop = new CancellationTokenSource();
            Task accepting = Task.Run(() => SocketAccepting.AcceptAllAsync(listener, certificate, gate, sink, stop));
            lock (_lock)
            {
                _listener = listener;
                _stop = stop;
                _accepting = accepting;
            }

            _ = WatchAsync(accepting, listener, stop);
            GameLog.Info("The door is open on port {0}", listener.Port);
            Changed?.Invoke(true, false);
            return listener.Port;
        }
        finally
        {
            _change.Release();
        }
    }

    /// <summary>Closes the door and keeps the connected players.</summary>
    /// <remarks>
    /// <para>Purpose: Nobody can join or rejoin until the door opens again.</para>
    /// <para>When to use: When the host stops letting players in, and when the game closes.</para>
    /// <para>Expected outcome: The listener is closed and the handshakes that were still running are cancelled. Does nothing when the door is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task CloseAsync()
    {
        await _change.WaitAsync().ConfigureAwait(false);
        try
        {
            await CloseCurrentAsync(broke: false).ConfigureAwait(false);
        }
        finally
        {
            _change.Release();
        }
    }

    /// <summary>Releases the certificate.</summary>
    /// <remarks>
    /// <para>Purpose: The certificate lives as long as the hosted game.</para>
    /// <para>When to use: After <see cref="CloseAsync"/>, when the game closes.</para>
    /// <para>Expected outcome: The certificate is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _certificate?.Dispose();
        _change.Dispose();
    }

    /// <summary>The fingerprint of the run's certificate, or null before the door first opened.</summary>
    public byte[]? Fingerprint => _certificate?.Fingerprint;

    /// <summary>Closes the current listener, if any.</summary>
    /// <param name="broke">Whether the listener failed by itself.</param>
    private async Task CloseCurrentAsync(bool broke)
    {
        SocketListener? listener;
        CancellationTokenSource? stop;
        Task accepting;
        lock (_lock)
        {
            listener = _listener;
            stop = _stop;
            accepting = _accepting;
            _listener = null;
            _stop = null;
        }

        if (listener is null || stop is null)
        {
            return;
        }

        await stop.CancelAsync().ConfigureAwait(false);
        await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        listener.Dispose();
        stop.Dispose();
        GameLog.Info(broke ? "The door closed because the listener failed" : "The door is closed");
        Changed?.Invoke(false, broke);
    }

    /// <summary>Notices a listener that broke by itself.</summary>
    /// <param name="accepting">The accept loop.</param>
    /// <param name="listener">The listener it serves.</param>
    /// <param name="stop">The loop's stop signal.</param>
    private async Task WatchAsync(Task accepting, SocketListener listener, CancellationTokenSource stop)
    {
        await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (stop.IsCancellationRequested)
        {
            return;
        }

        await _change.WaitAsync().ConfigureAwait(false);
        try
        {
            bool still;
            lock (_lock)
            {
                still = ReferenceEquals(_listener, listener);
            }

            if (still)
            {
                await CloseCurrentAsync(broke: true).ConfigureAwait(false);
            }
        }
        catch (ObjectDisposedException)
        {
            GameLog.Trace("The hosted game closed while the door was being checked");
        }
        finally
        {
            _change.Release();
        }
    }
}
