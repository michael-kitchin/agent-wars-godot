using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Storage;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Sessions;

/// <summary>Serves the replay requests of the clients from the match file.</summary>
/// <remarks>
/// <para>Purpose: Lets a client see a recorded turn only as its seat may see it, with at most one read of the file in flight for each client.</para>
/// <para>When to use: One for each session. The session loop calls <see cref="Handle"/> for each replay request and <see cref="Send"/> for each answer.</para>
/// <para>Expected outcome: Every request is answered with a replay message that carries its request number. It never changes the match and never broadcasts.</para>
/// <para>Exceptions: None escape. A failed read answers with a failed message, logged by its turn and exception type only.</para>
/// </remarks>
internal sealed class ReplayRequests(IMatchStore store, GameMap map, SeatClaims claims, Observers observers, Func<SessionEvent, Task> post)
{
    /// <summary>The sentence for a client that holds no seat and watches nothing.</summary>
    internal const string NoSeat = "Claim a seat first.";

    /// <summary>The sentence for a request that comes while the client's last one is still being read.</summary>
    internal const string Waiting = "Wait for the turn that is loading.";

    /// <summary>The sentence for a request that reaches a lobby, where no match has started.</summary>
    internal const string NotStarted = "The match has not started.";

    /// <summary>How much room an answer leaves under the socket's line limit for the envelope.</summary>
    private const int LineMargin = 4096;

    /// <summary>The clients that have a read in flight. Only the session loop touches it.</summary>
    private readonly HashSet<ClientConnection> _reading = [];

    /// <summary>Starts the read that a request asks for, or answers at once with a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every request answered and no client able to queue reads.</para>
    /// <para>When to use: On the session loop, for a <see cref="ReplayTurnsRequest"/> or a <see cref="ReplayStepRequest"/>.</para>
    /// <para>Expected outcome: A refusal for a client with no seat, or with a read in flight. Otherwise a read starts and its answer is posted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that asked.</param>
    /// <param name="request">The request.</param>
    public void Handle(ClientConnection client, ClientMessage request)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);
        ReplayViewer? viewer = observers.Contains(client) ? ReplayViewer.EverySide : claims.SeatOf(client) is { } seat ? ReplayViewer.Of(seat) : null;
        if (viewer is null)
        {
            client.Send(Refused(request, NoSeat));
            return;
        }

        if (!_reading.Add(client))
        {
            client.Send(Refused(request, Waiting));
            return;
        }

        _ = ReadAsync(client, request, viewer);
    }

    /// <summary>Answers a request with a refusal sentence.</summary>
    /// <remarks>
    /// <para>Purpose: A bare rejection has no request number, so the client's read would wait for ever.</para>
    /// <para>When to use: When the session refuses a replay request, such as one made after the match is over.</para>
    /// <para>Expected outcome: A replay message that carries the request number and the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that asked.</param>
    /// <param name="request">The request.</param>
    /// <param name="sentence">The sentence for the player.</param>
    public static void Refuse(ClientConnection client, ClientMessage request, string sentence) => client.Send(Refused(request, sentence));

    /// <summary>Sends an answer that a worker made, and lets the client ask again.</summary>
    /// <remarks>
    /// <para>Purpose: Only the session loop sends to a client.</para>
    /// <para>When to use: For each <see cref="ReplayAnswered"/> event.</para>
    /// <para>Expected outcome: The answer is queued for the client, unless it already left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answered">The event.</param>
    public void Send(ReplayAnswered answered)
    {
        ArgumentNullException.ThrowIfNull(answered);
        _reading.Remove(answered.Client);
        answered.Client.Send(answered.Answer);
    }

    /// <summary>Builds the refusal message for a request.</summary>
    private static HostMessage Refused(ClientMessage request, string sentence) => request switch
    {
        ReplayTurnsRequest turns => new ReplayTurnsUpdate(turns.Request, []) { Refusal = sentence },
        ReplayStepRequest step => new ReplayStepUpdate(step.Request, step.Turn, null) { Refusal = sentence },
        _ => throw new ArgumentException("Not a replay request.", nameof(request)),
    };

    /// <summary>Builds the failed message for a request.</summary>
    private static HostMessage Failed(ClientMessage request) => request switch
    {
        ReplayTurnsRequest turns => new ReplayTurnsUpdate(turns.Request, []) { Failed = true },
        ReplayStepRequest step => new ReplayStepUpdate(step.Request, step.Turn, null) { Failed = true },
        _ => throw new ArgumentException("Not a replay request.", nameof(request)),
    };

    /// <summary>Does the read on a worker and posts the answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the file read off the session loop.</para>
    /// <para>When to use: Started by <see cref="Handle"/>.</para>
    /// <para>Expected outcome: Exactly one <see cref="ReplayAnswered"/> is posted, also when the read fails or the answer is too large.</para>
    /// <para>Exceptions: None escape.</para>
    /// </remarks>
    private async Task ReadAsync(ClientConnection client, ClientMessage request, ReplayViewer viewer)
    {
        HostMessage answer;
        try
        {
            answer = request switch
            {
                ReplayTurnsRequest turns => new ReplayTurnsUpdate(turns.Request, await store.ReadRecordsAsync(ReplaySteps.Turns, CancellationToken.None).ConfigureAwait(false)),
                ReplayStepRequest step => StepUpdate(step, await store.ReadRecordsAsync(reader => ReplaySteps.Build(reader, map, step.Turn, viewer), CancellationToken.None).ConfigureAwait(false), viewer),
                _ => throw new ArgumentException("Not a replay request.", nameof(request)),
            };
            int size = MessageCodec.Encode(answer).Length;
            if (size > SocketLimits.MaxLineBytes - LineMargin || !HostMessageLimits.Accepts(answer))
            {
                // A client drops an answer over its limits without a word, so it would wait for the step for good.
                GameLog.Error(new MatchStorageException("A replay answer is too large."), "The replay answer for turn {0} is {1} bytes or holds too many items and was not sent", (request as ReplayStepRequest)?.Turn, size);
                answer = Failed(request);
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The exception's text can quote a path, so only its type is logged.
            GameLog.Error(new MatchStorageException("A replay read failed."), "A replay read failed for turn {0} ({1})", (request as ReplayStepRequest)?.Turn, exception.GetType().Name);
            answer = Failed(request);
        }

        try
        {
            await post(new ReplayAnswered(client, answer)).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Debug("A replay answer could not be posted ({0})", exception.GetType().Name);
        }
    }

    /// <summary>Makes the host message of a built step.</summary>
    private static ReplayStepUpdate StepUpdate(ReplayStepRequest request, ReplayStep step, ReplayViewer viewer) =>
        new(request.Request, step.Turn, step.View)
        {
            ViewBefore = step.ViewBefore,
            Playback = step.Playback,
            Sights = step.Sights,
            Births = step.Births,
            IsAllSides = viewer.IsEverySide,
        };
}
