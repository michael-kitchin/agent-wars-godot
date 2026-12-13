using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>How one attempt ended, before any retry decision.</summary>
/// <remarks>
/// <para>Purpose: Carries the outcome and the data of a finished attempt from <see cref="ChatAttempt"/> to <see cref="ChatTransport"/>.</para>
/// <para>When to use: Made only by <see cref="ChatAttempt"/>.</para>
/// <para>Expected outcome: Status and body for Ok and Http. A failure text for every attempt that ended without a reply.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Outcome">How the attempt ended.</param>
/// <param name="Status">The HTTP status, or null when no reply arrived.</param>
/// <param name="Body">The decoded body, or empty.</param>
/// <param name="Duration">How long the attempt took.</param>
/// <param name="Failure">The exception as text, or null when a reply arrived. It may hold the key, so the caller redacts it and logs it.</param>
internal sealed record AttemptResult(ModelCallOutcome Outcome, int? Status, string Body, TimeSpan Duration, string? Failure);

/// <summary>Sends one request and reads its reply, with the limits of the reference.</summary>
/// <remarks>
/// <para>Purpose: The whole request has one limit and the body has an idle limit and a total limit. The body is read raw in pieces of up to 16 KB, decompressed after the last piece, and then decoded as UTF-8, so a character split between pieces stays whole.</para>
/// <para>When to use: By <see cref="ChatTransport"/>, once for each send.</para>
/// <para>Expected outcome: An <see cref="AttemptResult"/>. Nothing is thrown for a limit, the caller's cancellation or a network failure.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="http">The client made by <see cref="OpenRouterHttp.CreateClient"/>.</param>
/// <param name="timings">The limits.</param>
internal sealed class ChatAttempt(HttpClient http, ModelCallTimings timings)
{
    /// <summary>The size of one read.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds one read, so the idle limit restarts often while a large body arrives.</para>
    /// <para>When to use: By the read loop.</para>
    /// <para>Expected outcome: 16 KB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int PieceSize = 16 * 1024;

    /// <summary>Posts the body and reads the reply.</summary>
    /// <remarks>
    /// <para>Purpose: One send of any request, a chat post or a list get. When a read or send is cancelled the caller's token is checked first, then the request limit, then the other two.</para>
    /// <para>When to use: For every send, including a resend.</para>
    /// <para>Expected outcome: Ok for 2xx, Http for another status, Timeout, StreamStall, Network or Cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request to send. The caller disposes it.</param>
    /// <param name="caller">The caller's token.</param>
    public async Task<AttemptResult> RunAsync(HttpRequestMessage request, CancellationToken caller)
    {
        GameLog.Debug("Sending a request to {0}", request.RequestUri?.AbsolutePath);
        var clock = Stopwatch.StartNew();
        using var requestLimit = new CancellationTokenSource(timings.Request);
        using var idleLimit = new CancellationTokenSource();
        using var totalLimit = new CancellationTokenSource();
        using var headerToken = CancellationTokenSource.CreateLinkedTokenSource(caller, requestLimit.Token);
        using var readToken = CancellationTokenSource.CreateLinkedTokenSource(caller, requestLimit.Token, idleLimit.Token, totalLimit.Token);
        try
        {
            using HttpResponseMessage response = await http
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, headerToken.Token)
                .ConfigureAwait(false);
            totalLimit.CancelAfter(timings.ReplyTotal);
            idleLimit.CancelAfter(timings.ReplyIdle);
            byte[] raw = await ReadPiecesAsync(response, idleLimit, readToken.Token).ConfigureAwait(false);
            string text = Decode(raw, response.Content.Headers.ContentEncoding);
            int status = (int)response.StatusCode;
            ModelCallOutcome outcome = status is >= 200 and < 300 ? ModelCallOutcome.Ok : ModelCallOutcome.Http;
            return new AttemptResult(outcome, status, text, clock.Elapsed, null);
        }
        catch (Exception exception) when (exception is OperationCanceledException or HttpRequestException or IOException or InvalidDataException)
        {
            // A damaged compressed body throws InvalidDataException, which is not an IOException.
            // An aborted connection can report an IO error before the cancellation, so the tokens decide first, as in the reference.
            ModelCallOutcome outcome = caller.IsCancellationRequested ? ModelCallOutcome.Cancelled
                : requestLimit.IsCancellationRequested ? ModelCallOutcome.Timeout
                : exception is OperationCanceledException || idleLimit.IsCancellationRequested || totalLimit.IsCancellationRequested ? ModelCallOutcome.StreamStall
                : ModelCallOutcome.Network;
            return new AttemptResult(outcome, null, string.Empty, clock.Elapsed, exception.ToString());
        }
    }

    /// <summary>Reads the raw body in pieces, restarting the idle limit after each one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the idle limit honest, because it sees the compressed pieces as they arrive.</para>
    /// <para>When to use: After the headers.</para>
    /// <para>Expected outcome: The whole raw body, still compressed.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">A limit was missed or the caller cancelled.</exception>
    private async Task<byte[]> ReadPiecesAsync(HttpResponseMessage response, CancellationTokenSource idleLimit, CancellationToken token)
    {
        await using Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var collected = new MemoryStream();
        byte[] piece = new byte[PieceSize];
        int count;
        while ((count = await stream.ReadAsync(piece, token).ConfigureAwait(false)) > 0)
        {
            collected.Write(piece, 0, count);
            idleLimit.CancelAfter(timings.ReplyIdle);
        }

        return collected.ToArray();
    }

    /// <summary>Decompresses by <c>Content-Encoding</c> and decodes as UTF-8, as the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: Decompresses only after the last piece, because a decompressing handler can hold back pieces that did arrive.</para>
    /// <para>When to use: Once, on the whole raw body.</para>
    /// <para>Expected outcome: The text. A body without a known encoding is decoded as it is.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">The compressed body is damaged.</exception>
    private static string Decode(byte[] raw, IEnumerable<string> encodings)
    {
        string encoding = string.Join(',', encodings).ToLowerInvariant();
        using var source = new MemoryStream(raw);
        Stream? decoder = encoding.Contains("gzip", StringComparison.Ordinal) ? new GZipStream(source, CompressionMode.Decompress)
            : encoding.Contains("deflate", StringComparison.Ordinal) ? new ZLibStream(source, CompressionMode.Decompress)
            : encoding.Contains("br", StringComparison.Ordinal) ? new BrotliStream(source, CompressionMode.Decompress)
            : null;
        if (decoder is null)
        {
            return new UTF8Encoding(false).GetString(raw);
        }

        using (decoder)
        using (var plain = new MemoryStream())
        {
            try
            {
                decoder.CopyTo(plain);
            }
            catch (InvalidOperationException exception)
            {
                // Brotli reports damaged data this way, while gzip and deflate throw InvalidDataException themselves.
                GameLog.Error(exception, "A {0} reply of {1} bytes could not be decompressed", encoding, raw.Length);
                throw new InvalidDataException("The compressed body is damaged.", exception);
            }

            return new UTF8Encoding(false).GetString(plain.ToArray());
        }
    }
}
