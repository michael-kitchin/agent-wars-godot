using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace AgentWars.Core.Tests.Support;

/// <summary>One reply that <see cref="ScriptedModelServer"/> gives to the next request.</summary>
/// <remarks>
/// <para>Purpose: Describes a status, headers, the body in pieces, pauses and failures such as a dropped connection.</para>
/// <para>When to use: Pass it to <see cref="ScriptedModelServer.Enqueue"/>.</para>
/// <para>Expected outcome: A chunked HTTP reply, so each piece is its own write.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ScriptedReply
{
    /// <summary>The HTTP status.</summary>
    public int Status { get; init; } = 200;

    /// <summary>Extra headers, such as <c>Content-Encoding</c>.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Headers { get; init; } = [];

    /// <summary>The body, one array for each piece that is sent.</summary>
    public IReadOnlyList<byte[]> Pieces { get; init; } = [];

    /// <summary>How long to wait before the headers.</summary>
    public TimeSpan PauseBeforeHeaders { get; init; }

    /// <summary>How long to wait before each piece.</summary>
    public TimeSpan PauseBetweenPieces { get; init; }

    /// <summary>Close the connection after the request arrives and send nothing.</summary>
    public bool DropConnection { get; init; }

    /// <summary>Read the request and never answer.</summary>
    public bool NeverAnswer { get; init; }

    /// <summary>Send the pieces and then neither end the body nor close the connection.</summary>
    public bool StallAfterPieces { get; init; }

    /// <summary>Send the pieces and then close the connection without ending the body.</summary>
    public bool DropAfterPieces { get; init; }

    /// <summary>Makes a reply with a text body in one piece.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the usual case.</para>
    /// <para>When to use: When the body is plain text or JSON.</para>
    /// <para>Expected outcome: A reply with one UTF-8 piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The status.</param>
    /// <param name="body">The body text.</param>
    public static ScriptedReply Text(int status, string body) =>
        new() { Status = status, Pieces = [Encoding.UTF8.GetBytes(body)] };
}

/// <summary>One request that the server received.</summary>
/// <remarks>
/// <para>Purpose: Lets a test check the path, the headers and the body that were sent.</para>
/// <para>When to use: Read from <see cref="ScriptedModelServer.Requests"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Method">The HTTP method.</param>
/// <param name="Path">The request path.</param>
/// <param name="Headers">The headers, with names compared ignoring case.</param>
/// <param name="Body">The body as UTF-8 text.</param>
public sealed record CapturedRequest(string Method, string Path, IReadOnlyDictionary<string, string> Headers, string Body);

/// <summary>A small HTTP server on the loopback address that plays scripted replies.</summary>
/// <remarks>
/// <para>Purpose: Lets tests exercise the transport against slow, broken and compressed replies without a network. It uses <see cref="TcpListener"/>, because <c>HttpListener</c> needs special rights on some Windows machines.</para>
/// <para>When to use: <c>await using</c> one in a test, enqueue replies, and point the client at <see cref="Address"/>.</para>
/// <para>Expected outcome: Each request takes the next queued reply, or gets a 500 when none is left.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ScriptedModelServer : IAsyncDisposable
{
    /// <summary>The listener.</summary>
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    /// <summary>Ends every waiting read and pause at disposal.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The replies that have not been used.</summary>
    private readonly ConcurrentQueue<ScriptedReply> _replies = new();

    /// <summary>The requests in the order they arrived.</summary>
    private readonly ConcurrentQueue<CapturedRequest> _requests = new();

    /// <summary>Counts each arrived request for <see cref="WaitForRequestsAsync"/>.</summary>
    private readonly SemaphoreSlim _arrived = new(0);

    /// <summary>The open connections, closed at disposal.</summary>
    private readonly ConcurrentBag<TcpClient> _clients = [];

    /// <summary>The accept loop.</summary>
    private readonly Task _accepting;

    /// <summary>Starts listening on a free port.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the server for a test.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: <see cref="Address"/> is ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ScriptedModelServer()
    {
        _listener.Start();
        _accepting = Task.Run(AcceptLoopAsync);
    }

    /// <summary>The address of the server, with a trailing slash.</summary>
    public Uri Address => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");

    /// <summary>The requests that have arrived.</summary>
    public IReadOnlyList<CapturedRequest> Requests => [.. _requests];

    /// <summary>Queues a reply for a later request.</summary>
    /// <remarks>
    /// <para>Purpose: Scripts the server.</para>
    /// <para>When to use: Before the request that should get it.</para>
    /// <para>Expected outcome: Replies are used in the order queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reply">The reply.</param>
    public void Enqueue(ScriptedReply reply) => _replies.Enqueue(reply);

    /// <summary>Waits until the given number of requests have arrived.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for an event and not for a fixed time.</para>
    /// <para>When to use: Before cancelling during a request.</para>
    /// <para>Expected outcome: Returns when the count is reached.</para>
    /// </remarks>
    /// <exception cref="TimeoutException">The requests did not arrive within 30 seconds.</exception>
    /// <param name="count">The number of requests to wait for.</param>
    public async Task WaitForRequestsAsync(int count)
    {
        using var give = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (_requests.Count < count)
        {
            try
            {
                await _arrived.WaitAsync(give.Token);
            }
            catch (OperationCanceledException)
            {
                throw new TimeoutException($"Only {_requests.Count} of {count} requests arrived.");
            }
        }
    }

    /// <summary>Stops the server and closes every connection.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the port and ends paused replies.</para>
    /// <para>When to use: Implicitly, with <c>await using</c>.</para>
    /// <para>Expected outcome: Nothing is left running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        foreach (TcpClient client in _clients)
        {
            client.Dispose();
        }

        await _accepting.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
        _arrived.Dispose();
    }

    /// <summary>Accepts connections until disposal.</summary>
    private async Task AcceptLoopAsync()
    {
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(_stop.Token);
                _clients.Add(client);
                _ = Task.Run(() => ServeAsync(client));
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or SocketException)
        {
            // The server is stopping.
        }
    }

    /// <summary>Serves the requests of one connection.</summary>
    private async Task ServeAsync(TcpClient client)
    {
        try
        {
            NetworkStream stream = client.GetStream();
            while (!_stop.IsCancellationRequested)
            {
                CapturedRequest? request = await ReadRequestAsync(stream);
                if (request is null)
                {
                    return;
                }

                _requests.Enqueue(request);
                _arrived.Release();
                ScriptedReply reply = _replies.TryDequeue(out ScriptedReply? next) ? next : ScriptedReply.Text(500, "The script has no more replies.");
                if (!await RespondAsync(stream, reply))
                {
                    return;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or SocketException or ObjectDisposedException or OperationCanceledException)
        {
            // The client or the server closed the connection.
        }
        finally
        {
            client.Dispose();
        }
    }

    /// <summary>Writes a reply, and says whether the connection can be used again.</summary>
    private async Task<bool> RespondAsync(NetworkStream stream, ScriptedReply reply)
    {
        if (reply.DropConnection)
        {
            return false;
        }

        if (reply.NeverAnswer)
        {
            await Task.Delay(Timeout.Infinite, _stop.Token);
        }

        await Task.Delay(reply.PauseBeforeHeaders, _stop.Token);
        var head = new StringBuilder();
        head.Append("HTTP/1.1 ").Append(reply.Status).Append(" Scripted\r\n");
        head.Append("Content-Type: application/json\r\nTransfer-Encoding: chunked\r\n");
        foreach (KeyValuePair<string, string> header in reply.Headers)
        {
            head.Append(header.Key).Append(": ").Append(header.Value).Append("\r\n");
        }

        head.Append("\r\n");
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head.ToString()), _stop.Token);
        foreach (byte[] piece in reply.Pieces)
        {
            await Task.Delay(reply.PauseBetweenPieces, _stop.Token);
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"{piece.Length:x}\r\n"), _stop.Token);
            await stream.WriteAsync(piece, _stop.Token);
            await stream.WriteAsync("\r\n"u8.ToArray(), _stop.Token);
        }

        if (reply.StallAfterPieces)
        {
            await Task.Delay(Timeout.Infinite, _stop.Token);
        }

        if (reply.DropAfterPieces)
        {
            return false;
        }

        await stream.WriteAsync("0\r\n\r\n"u8.ToArray(), _stop.Token);
        return true;
    }

    /// <summary>Reads one request, or null when the client has closed the connection.</summary>
    private async Task<CapturedRequest?> ReadRequestAsync(NetworkStream stream)
    {
        string? start = await ReadLineAsync(stream);
        if (string.IsNullOrEmpty(start))
        {
            return null;
        }

        string[] parts = start.Split(' ');
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (await ReadLineAsync(stream) is { Length: > 0 } line)
        {
            int colon = line.IndexOf(':', StringComparison.Ordinal);
            headers[line[..colon]] = line[(colon + 1)..].Trim();
        }

        int length = headers.TryGetValue("Content-Length", out string? text) ? int.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : 0;
        byte[] body = new byte[length];
        await stream.ReadExactlyAsync(body, _stop.Token);
        return new CapturedRequest(parts[0], parts[1], headers, Encoding.UTF8.GetString(body));
    }

    /// <summary>Reads a line that ends with CRLF, or null at the end of the stream.</summary>
    private async Task<string?> ReadLineAsync(NetworkStream stream)
    {
        var bytes = new List<byte>();
        byte[] one = new byte[1];
        while (await stream.ReadAsync(one, _stop.Token) == 1)
        {
            if (one[0] == '\n')
            {
                if (bytes.Count > 0 && bytes[^1] == '\r')
                {
                    bytes.RemoveAt(bytes.Count - 1);
                }

                return Encoding.ASCII.GetString([.. bytes]);
            }

            bytes.Add(one[0]);
        }

        return null;
    }
}
