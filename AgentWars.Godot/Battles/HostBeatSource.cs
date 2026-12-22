using System.Collections.Immutable;
using AgentWars.Core.Storage;
using AgentWars.Godot.Play;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Battles;

/// <summary>Gives the beat replay the beats that the host cuts for this client.</summary>
/// <remarks>
/// <para>Purpose: A client reads the recorded beats of a battle only through the host, which projects each one by the battle's own sight rule. This source sends one request at a time, as <c>HostReplaySource</c> does for turns.</para>
/// <para>When to use: <see cref="BeatReplay"/> makes one each time the beat replay is turned on, feeds it the updates with <see cref="Take"/> and closes it when the replay ends.</para>
/// <para>Expected outcome: The list of beats is fixed by the first answer. A stale answer is dropped. <see cref="BattleEnded"/> is set when any answer says that the battle is no longer open.</para>
/// <para>Exceptions: None from the members. A failed or refused read ends its task in a <see cref="MatchStorageException"/>, which names no file.</para>
/// </remarks>
internal sealed class HostBeatSource
{
    /// <summary>The match's session, which sends the requests.</summary>
    private readonly IMatchSession _session;

    /// <summary>The id of the battle.</summary>
    private readonly string _battle;

    /// <summary>Numbers the requests and tells the answer that is awaited.</summary>
    private readonly ReplayRequestCounter _counter = new();

    /// <summary>The wait for the list of beats, or null when none runs.</summary>
    private TaskCompletionSource<string?>? _opening;

    /// <summary>The wait for a step, or null when none runs.</summary>
    private TaskCompletionSource<BeatFrame>? _reading;

    /// <summary>Makes a source for one battle.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the session and the battle that the requests name.</para>
    /// <para>When to use: When the beat replay is turned on.</para>
    /// <para>Expected outcome: A source that has sent nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The match's session.</param>
    /// <param name="battle">The id of the battle.</param>
    public HostBeatSource(IMatchSession session, string battle)
    {
        _session = session;
        _battle = battle;
    }

    /// <summary>Gets the recorded beats, lowest first, once <see cref="OpenAsync"/> has ended.</summary>
    public ImmutableArray<int> Beats { get; private set; } = [];

    /// <summary>Gets a value saying that an answer told that the battle is no longer open.</summary>
    public bool BattleEnded { get; private set; }

    /// <summary>Gets the sentence for the player when the last read failed or was refused, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Asks the host for the list of beats that can be replayed.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes <see cref="Beats"/>.</para>
    /// <para>When to use: Once, when the replay is turned on.</para>
    /// <para>Expected outcome: A task that ends with null, or with the sentence for the player when the host refused the replay.</para>
    /// <para>Exceptions: The task faults when the list cannot be read, with a <see cref="MatchStorageException"/>, or is canceled by <see cref="Close"/>.</para>
    /// </remarks>
    public Task<string?> OpenAsync()
    {
        _opening = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _session.ReplayBeats(_counter.Next(), _battle);
        return _opening.Task;
    }

    /// <summary>Asks the host for one beat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the player the frame of a step.</para>
    /// <para>When to use: One at a time, for an index into <see cref="Beats"/>.</para>
    /// <para>Expected outcome: A task that ends with the frame. A refusal or a failure faults it with a <see cref="MatchStorageException"/> that carries the sentence.</para>
    /// <para>Exceptions: The returned task faults for a bad index or a read in flight.</para>
    /// </remarks>
    /// <param name="index">The step's index.</param>
    public Task<BeatFrame> ReadAsync(int index)
    {
        // A sentence from an earlier step must not be shown for this one.
        Problem = null;
        if (_reading is { Task.IsCompleted: false } || _counter.Waiting || index < 0 || index >= Beats.Length)
        {
            return Task.FromException<BeatFrame>(new MatchStorageException(ReplayAvailability.BeatFailed));
        }

        _reading = new TaskCompletionSource<BeatFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        _session.ReplayBeat(_counter.Next(), _battle, Beats[index]);
        return _reading.Task;
    }

    /// <summary>Takes an update that may be an answer.</summary>
    /// <remarks>
    /// <para>Purpose: Finishes the wait that the answer belongs to.</para>
    /// <para>When to use: For every update that the screen reads while the beat replay is on.</para>
    /// <para>Expected outcome: True for a beat answer, whether it was awaited or stale.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool Take(ClientUpdate update)
    {
        switch (update)
        {
            case ReplayBeatsArrived { Answer: var beats }:
                if (_counter.IsAwaited(beats.Request) && _opening is { } opening)
                {
                    FinishOpening(opening, beats);
                }

                return true;
            case ReplayBeatArrived { Answer: var beat }:
                if (_counter.IsAwaited(beat.Request) && _reading is { } reading)
                {
                    FinishReading(reading, beat);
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

    /// <summary>Notes that a refusal tells the battle is over.</summary>
    private void Note(string? refusal)
    {
        Problem = refusal ?? ReplayAvailability.BeatFailed;
        BattleEnded |= string.Equals(refusal, ReplayAvailability.BattleEnded, StringComparison.Ordinal);
    }

    /// <summary>Ends the wait for the list of beats.</summary>
    private void FinishOpening(TaskCompletionSource<string?> opening, ReplayBeatsUpdate answer)
    {
        if (answer.Refusal is { } refusal)
        {
            Note(refusal);
            opening.TrySetResult(refusal);
        }
        else if (answer.Failed)
        {
            Note(null);
            opening.TrySetException(new MatchStorageException(ReplayAvailability.BeatFailed));
        }
        else
        {
            Beats = answer.Beats.IsDefault ? [] : answer.Beats;
            opening.TrySetResult(null);
        }
    }

    /// <summary>Ends the wait for a step.</summary>
    private void FinishReading(TaskCompletionSource<BeatFrame> reading, ReplayBeatUpdate answer)
    {
        if (answer.Refusal is not null || answer.Failed || answer.View is null)
        {
            Note(answer.Refusal);
            reading.TrySetException(new MatchStorageException(Problem!));
            return;
        }

        reading.TrySetResult(new BeatFrame(answer.Beat, answer.View, answer.ViewBefore, answer.Playback));
    }
}
