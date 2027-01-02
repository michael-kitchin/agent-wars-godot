using System.Collections.Immutable;
using AgentWars.Core.Timelines;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>Gives the replay player the steps that the host cuts for this client.</summary>
/// <remarks>
/// <para>Purpose: A client reads the recorded turns and beats of the match only through the host, which projects each one for the client's seat with fog. This source sends one request at a time and builds the frame of each answer on a worker.</para>
/// <para>When to use: <see cref="LiveReplay"/> makes one each time replay is turned on over a running match, feeds it the updates with <see cref="Take"/> and closes it when replay ends.</para>
/// <para>Expected outcome: The list of steps is read once and fixed by the first answer, and the newest frames are kept. A stale answer, one for a request that was given up, is dropped.</para>
/// <para>Exceptions: None from the members. A failed or refused read ends its task in a <see cref="MatchStorageException"/>, which names no file.</para>
/// </remarks>
internal sealed class HostReplaySource : IOpenedReplaySource
{
    /// <summary>The match's session, which sends the requests.</summary>
    private readonly IMatchSession _session;

    /// <summary>The match's map.</summary>
    private readonly GameMap _map;

    /// <summary>The seat of this client's newest view, or null for an observer.</summary>
    private readonly Func<SeatId?> _viewer;

    /// <summary>Numbers the requests and tells the answer that is awaited.</summary>
    private readonly ReplayRequestCounter _counter = new();

    /// <summary>The frames that were read last.</summary>
    private readonly FrameCache _cache = new();

    /// <summary>The place of the step that <see cref="_reading"/> waits for.</summary>
    private int _readingStep;

    /// <summary>The wait for the list of steps, or null when none runs.</summary>
    private TaskCompletionSource<string?>? _opening;

    /// <summary>The wait for a step, or null when none runs.</summary>
    private TaskCompletionSource<ReplayFrame>? _reading;

    /// <summary>Makes a source over a session.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the session, the map and the seat that the boards are made for.</para>
    /// <para>When to use: When replay is turned on.</para>
    /// <para>Expected outcome: A source that has sent nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The match's session.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="viewer">Gives the seat of the client's newest view, or null for an observer.</param>
    public HostReplaySource(IMatchSession session, GameMap map, Func<SeatId?> viewer)
    {
        _session = session;
        _map = map;
        _viewer = viewer;
    }

    /// <inheritdoc />
    public ImmutableArray<TimelineStep> Steps { get; private set; } = [];

    /// <summary>Asks the host for the list of steps that can be replayed.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes <see cref="Steps"/>.</para>
    /// <para>When to use: Once, when the replay is turned on.</para>
    /// <para>Expected outcome: A task that ends with null, or with the sentence for the player when the host refused the replay.</para>
    /// <para>Exceptions: The task faults when the list cannot be read, with a <see cref="MatchStorageException"/>, or is canceled by <see cref="Close"/>.</para>
    /// </remarks>
    public Task<string?> OpenAsync()
    {
        _opening = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _session.ReplayTimeline(_counter.Next());
        return _opening.Task;
    }

    /// <inheritdoc />
    public Task<ReplayFrame> ReadAsync(int index, CancellationToken cancellationToken)
    {
        if (_reading is { Task.IsCompleted: false } || _counter.Waiting || index < 0 || index >= Steps.Length)
        {
            return Task.FromException<ReplayFrame>(new MatchStorageException("A replay step cannot be asked for now."));
        }

        if (_cache.Find(index) is { } kept)
        {
            return Task.FromResult(kept);
        }

        _reading = new TaskCompletionSource<ReplayFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        _readingStep = index;
        _session.ReplayStep(_counter.Next(), Steps[index]);
        return _reading.Task;
    }

    /// <summary>Takes an update that may be an answer.</summary>
    /// <remarks>
    /// <para>Purpose: Finishes the wait that the answer belongs to.</para>
    /// <para>When to use: For every update that the screen reads while replay is on.</para>
    /// <para>Expected outcome: True for a replay answer, whether it was awaited or stale. False for any other update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool Take(ClientUpdate update)
    {
        switch (update)
        {
            case ReplayTimelineArrived { Answer: var timeline }:
                if (_counter.IsAwaited(timeline.Request) && _opening is { } opening)
                {
                    FinishOpening(opening, timeline);
                }

                return true;
            case ReplayStepArrived { Answer: var step }:
                if (_counter.IsAwaited(step.Request) && _reading is { } reading)
                {
                    FinishReading(reading, step);
                }

                return true;
            default:
                return false;
        }
    }

    /// <summary>Gives up every read that waits.</summary>
    /// <remarks>
    /// <para>Purpose: A replay that is left must not wait for an answer that will never be shown.</para>
    /// <para>When to use: When the replay closes.</para>
    /// <para>Expected outcome: Pending tasks are canceled, and a late answer is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        _counter.Drop();
        _opening?.TrySetCanceled();
        _reading?.TrySetCanceled();
    }

    /// <summary>Ends the wait for the list of steps.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal gives its sentence, a failure faults the wait, and a list is kept.</para>
    /// <para>When to use: When the awaited answer arrives.</para>
    /// <para>Expected outcome: The wait is over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opening">The wait.</param>
    /// <param name="answer">The answer.</param>
    private void FinishOpening(TaskCompletionSource<string?> opening, ReplayTimelineUpdate answer)
    {
        if (answer.Refusal is { } refusal)
        {
            opening.TrySetResult(refusal);
        }
        else if (answer.Failed)
        {
            opening.TrySetException(new MatchStorageException("The steps could not be read."));
        }
        else
        {
            Steps = answer.Runs.IsDefault ? [] : TimelineRuns.Unpack(answer.Runs);
            opening.TrySetResult(null);
        }
    }

    /// <summary>Ends the wait for a step.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the frame on a worker, so the main thread never makes boards.</para>
    /// <para>When to use: When the awaited answer arrives.</para>
    /// <para>Expected outcome: The wait ends with a frame, or with a fault for a refused or failed step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reading">The wait.</param>
    /// <param name="answer">The answer.</param>
    private void FinishReading(TaskCompletionSource<ReplayFrame> reading, ReplayStepUpdate answer)
    {
        if (answer.Refusal is not null || answer.Failed || answer.View is null)
        {
            reading.TrySetException(new MatchStorageException("The step could not be read."));
            return;
        }

        SeatId? viewer = _viewer();
        int index = _readingStep;
        _ = Task.Run(() =>
        {
            try
            {
                var step = new ReplayStep
                {
                    Step = answer.Step,
                    View = answer.View,
                    ViewBefore = answer.ViewBefore,
                    Playback = answer.Playback,
                    Sights = answer.Sights,
                    Births = answer.Births,
                    Reports = answer.Reports,
                    PlaysTurn = answer.PlaysTurn,
                    Battle = answer.Battle,
                    BattleEnd = answer.BattleEnd,
                    OwnBattleEnd = answer.OwnBattleEnd,
                };
                ReplayFrame frame = ReplayStepFrames.Build(_map, step, viewer, answer.IsAllSides);
                _cache.Add(index, frame);
                reading.TrySetResult(frame);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                reading.TrySetException(new MatchStorageException("The step could not be built (" + exception.GetType().Name + ")."));
            }
        });
    }
}
