using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Timelines;
using AgentWars.Core.Views;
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
internal sealed class ReplayRequests(IMatchStore store, HostedMatch match, SeatClaims claims, Observers observers, BattleSightIndex sights, Func<SessionEvent, Task> post)
{
    /// <summary>The match's map.</summary>
    private readonly GameMap _map = match.Map;

    /// <summary>The sentence for a client that holds no seat and watches nothing.</summary>
    internal const string NoSeat = "Claim a seat first.";

    /// <summary>The sentence for a request that comes while the client's last one is still being read.</summary>
    internal const string Waiting = "Wait for the turn that is loading.";

    /// <summary>The sentence for a request that reaches a lobby, where no match has started.</summary>
    internal const string NotStarted = "The match has not started.";

    /// <summary>The sentence for a beat request when the battle is not open, or not shown to this client.</summary>
    /// <remarks>The client closes its beat replay on this sentence. <c>ReplayAvailability.BattleEnded</c> in the presentation library holds the same text, because the two libraries do not reference each other.</remarks>
    internal const string BattleNotOpen = "The battle is over, so the replay was closed.";

    /// <summary>The sentence for a beat that the asking seat did not see.</summary>
    internal const string NotInSight = "This beat was out of your side's sight.";

    /// <summary>The sentence for a step that is not in the asking viewer's timeline, whether it is hidden or unknown.</summary>
    internal const string NotInHistory = "This step is not in your side's history.";

    /// <summary>The sentence for a history with more steps than one list can name.</summary>
    internal const string TooLong = "This match's history is too long to replay.";

    /// <summary>How much room an answer leaves under the socket's line limit for the envelope.</summary>
    private const int LineMargin = 4096;

    /// <summary>The clients that have a read in flight. Only the session loop touches it.</summary>
    private readonly HashSet<ClientConnection> _reading = [];

    /// <summary>Starts the read that a request asks for, or answers at once with a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every request answered and no client able to queue reads.</para>
    /// <para>When to use: On the session loop, for a replay request of the turns or of a battle's beats.</para>
    /// <para>Expected outcome: A refusal for a client with no seat, for a beat request that names a battle that is not open or that the client does not see, or with a read in flight. Otherwise a read starts and its answer is posted.</para>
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

        if (request is ReplayBeatsRequest or ReplayBeatRequest && !Shows(request, viewer))
        {
            client.Send(Refused(request, BattleNotOpen));
            return;
        }

        if (!_reading.Add(client))
        {
            client.Send(Refused(request, Waiting));
            return;
        }

        _ = ReadAsync(client, request, viewer);
    }

    /// <summary>Tells whether the battle that a beat request names is the open one and this viewer sees it.</summary>
    /// <remarks>
    /// <para>Purpose: A closed or hidden battle must not be read through a replay request. It runs on the session loop before the read, so the state is consistent.</para>
    /// <para>When to use: By <see cref="Handle"/>, for the two beat requests.</para>
    /// <para>Expected outcome: True only when a battle is open, its id is the one named and <see cref="BattleViews.Sees"/> says yes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool Shows(ClientMessage request, ReplayViewer viewer)
    {
        string named = request switch { ReplayBeatsRequest beats => beats.Battle, ReplayBeatRequest beat => beat.Battle, _ => string.Empty };
        MatchState state = match.State;
        return state.Battle is { } open && string.Equals(open.Id.Value, named, StringComparison.Ordinal) && BattleViews.Sees(_map, state, open, viewer.Seat);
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
        ReplayTimelineRequest timeline => new ReplayTimelineUpdate(timeline.Request, []) { Refusal = sentence },
        ReplayTurnsRequest turns => new ReplayTurnsUpdate(turns.Request, []) { Refusal = sentence },
        ReplayStepRequest step => new ReplayStepUpdate(step.Request, step.Step, null) { Refusal = sentence },
        ReplayBeatsRequest beats => new ReplayBeatsUpdate(beats.Request, beats.Battle, []) { Refusal = sentence },
        ReplayBeatRequest beat => new ReplayBeatUpdate(beat.Request, beat.Beat, null) { Refusal = sentence },
        _ => throw new ArgumentException("Not a replay request.", nameof(request)),
    };

    /// <summary>Builds the failed message for a request.</summary>
    private static HostMessage Failed(ClientMessage request) => request switch
    {
        ReplayTimelineRequest timeline => new ReplayTimelineUpdate(timeline.Request, []) { Failed = true },
        ReplayTurnsRequest turns => new ReplayTurnsUpdate(turns.Request, []) { Failed = true },
        ReplayStepRequest step => new ReplayStepUpdate(step.Request, step.Step, null) { Failed = true },
        ReplayBeatsRequest beats => new ReplayBeatsUpdate(beats.Request, beats.Battle, []) { Failed = true },
        ReplayBeatRequest beat => new ReplayBeatUpdate(beat.Request, beat.Beat, null) { Failed = true },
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
        // Read on the session loop, before the first await.
        bool hasEnded = match.State.Result is not null;
        bool hidesRecords = viewer.IsEverySide && ServiceRecordAccess.IsHiddenFrom(match, claims, client);
        HostMessage answer;
        try
        {
            answer = request switch
            {
                ReplayTimelineRequest timeline => TimelineUpdate(timeline, await store.ReadRecordsAsync(reader => ReplayTimeline.For(reader.FrameMarks(), viewer, sights), CancellationToken.None).ConfigureAwait(false)),
                ReplayTurnsRequest turns => new ReplayTurnsUpdate(turns.Request, await store.ReadRecordsAsync(ReplaySteps.Turns, CancellationToken.None).ConfigureAwait(false)),
                ReplayStepRequest step => StepUpdate(step, await store.ReadRecordsAsync(reader => ReplaySteps.Build(reader, _map, step.Step, viewer, sights, hasEnded), CancellationToken.None).ConfigureAwait(false), viewer, hidesRecords),
                ReplayBeatsRequest beats => new ReplayBeatsUpdate(beats.Request, beats.Battle, await store.ReadRecordsAsync(reader => ReplaySteps.Beats(reader, new BattleId(beats.Battle)), CancellationToken.None).ConfigureAwait(false)),
                ReplayBeatRequest beat => BeatUpdate(beat, await store.ReadRecordsAsync(reader => ReplaySteps.BuildBeat(reader, _map, new BattleId(beat.Battle), beat.Beat, viewer), CancellationToken.None).ConfigureAwait(false)),
                _ => throw new ArgumentException("Not a replay request.", nameof(request)),
            };
            if (Fitting(answer, SocketLimits.MaxLineBytes - LineMargin) is { } fitting)
            {
                answer = fitting;
            }
            else
            {
                // A client drops an answer over its limits without a word, so it would wait for the step for good.
                GameLog.Error(new MatchStorageException("A replay answer is too large."), "The replay answer for step {0} is too large or holds too many items and was not sent", NumberOf(request));
                answer = Failed(request);
            }
        }
        catch (TimelineStepMissingException)
        {
            // Nothing about the step is logged, because a client sends the battle's name and a hidden step must look as an unknown one does.
            answer = Refused(request, NotInHistory);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The exception's text can quote a path, so only its type is logged.
            GameLog.Error(new MatchStorageException("A replay read failed."), "A replay read failed for step {0} ({1})", NumberOf(request), exception.GetType().Name);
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

    /// <summary>Gives an answer that a client accepts, leaving parts of a step out when only they make it too large.</summary>
    /// <remarks>
    /// <para>Purpose: A step and its map must still load, so parts go one after another until it fits.</para>
    /// <para>When to use: By <see cref="ReadAsync"/>, on each answer.</para>
    /// <para>Expected outcome: The answer, or the step without its reports, then its battle's end, then for a beat its lead-in. Null when it is too large even so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The built answer.</param>
    /// <param name="maxBytes">The most bytes that the answer may take.</param>
    internal static HostMessage? Fitting(HostMessage answer, int maxBytes)
    {
        if (Fits(answer))
        {
            return answer;
        }

        if (answer is not ReplayStepUpdate step)
        {
            return null;
        }

        ReplayStepUpdate[] smaller =
        [
            step with { Reports = [] },
            step with { Reports = [], BattleEnd = null },
        ];
        if (step.Step.IsBeat)
        {
            smaller = [.. smaller, smaller[^1] with { ViewBefore = null, Playback = null, Sights = [], PlaysTurn = false }];
        }

        GameLog.Debug("Parts of a replay step of turn {0} are too large to send", step.Turn);
        return smaller.FirstOrDefault(Fits);

        bool Fits(HostMessage message) => MessageCodec.Encode(message).Length <= maxBytes && HostMessageLimits.Accepts(message);
    }

    /// <summary>Makes the host message of a list of steps, or refuses a history that one list cannot name.</summary>
    internal static HostMessage TimelineUpdate(ReplayTimelineRequest request, ImmutableArray<TimelineStep> steps)
    {
        ImmutableArray<TimelineRun> runs = TimelineRuns.Pack(steps);
        return steps.Length > HostMessageLimits.MaxTimelineSteps || runs.Length > HostMessageLimits.MaxTimelineRuns
            ? Refused(request, TooLong)
            : new ReplayTimelineUpdate(request.Request, runs);
    }

    /// <summary>Gives the turn or beat that a request names, for the log.</summary>
    private static int? NumberOf(ClientMessage request) => request switch { ReplayStepRequest step => step.Step.Turn, ReplayBeatRequest beat => beat.Beat, _ => null };

    /// <summary>Makes the host message of a built beat, or refuses it when this seat did not see the beat.</summary>
    private static ReplayBeatUpdate BeatUpdate(ReplayBeatRequest request, ReplayBeat beat) =>
        beat.View is null
            ? new ReplayBeatUpdate(request.Request, request.Beat, null) { Refusal = NotInSight }
            : new ReplayBeatUpdate(request.Request, beat.Beat, beat.View) { ViewBefore = beat.ViewBefore, Playback = beat.Playback };

    /// <summary>Makes the host message of a built step.</summary>
    private static ReplayStepUpdate StepUpdate(ReplayStepRequest request, ReplayStep step, ReplayViewer viewer, bool hidesRecords) =>
        new(request.Request, step.Step, step.View)
        {
            PlaysTurn = step.PlaysTurn,
            Battle = step.Battle,
            BattleEnd = step.BattleEnd,
            ViewBefore = step.ViewBefore,
            Playback = step.Playback,
            Sights = step.Sights,
            Reports = step.Reports,
            Births = hidesRecords ? ServiceRecordAccess.Without(step.Births) : step.Births,
            IsAllSides = viewer.IsEverySide,
        };
}
