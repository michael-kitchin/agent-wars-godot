using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Timelines;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Replay;

/// <summary>Turns the steps of a recording into frames that are ready to draw.</summary>
/// <remarks>
/// <para>Purpose: Builds the boards and the animation of a step, and keeps the last eight frames so that stepping back and forth and slider previews are instant. The map must already be the one the recording fits.</para>
/// <para>When to use: One for each open recording. <see cref="Read"/> may run on any worker thread, and two reads may overlap.</para>
/// <para>Expected outcome: A frame for each turn and battle beat. A damaged one throws the recording's exception, which the client shows as "That step could not be loaded."</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public sealed class ReplayFrames : IReplayFrameSource
{
    /// <summary>The recording.</summary>
    private readonly MatchRecording _recording;

    /// <summary>The map.</summary>
    private readonly GameMap _map;

    /// <summary>The frames that were read last.</summary>
    private readonly FrameCache _cache = new();

    /// <summary>Creates the frames of a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Joins a recording with the map it is drawn on.</para>
    /// <para>When to use: After the map is loaded, <see cref="MatchRecording.CheckMap"/> passed and <see cref="MatchRecording.WithBattles"/> gave the steps.</para>
    /// <para>Expected outcome: A reader of frames.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="recording">The recording.</param>
    /// <param name="map">The map.</param>
    public ReplayFrames(MatchRecording recording, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(recording);
        ArgumentNullException.ThrowIfNull(map);
        _recording = recording;
        _map = map;
    }

    /// <summary>The steps of the recording: its turns and the beats of its battles.</summary>
    /// <remarks>
    /// <para>Purpose: The label, the slider and the step field read them.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: The steps in the order in which they showed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TimelineStep> Steps => _recording.Steps;

    /// <summary>Reads the frame of a step on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: The player asks every frame source the same way.</para>
    /// <para>When to use: When the player wants a step it does not hold.</para>
    /// <para>Expected outcome: A task that ends with the frame, or faults as <see cref="Read"/> does.</para>
    /// <para>Exceptions: The task faults with <see cref="RecordingException"/> for a damaged step and <see cref="ArgumentOutOfRangeException"/> for a step that does not exist.</para>
    /// </remarks>
    /// <param name="index">The step, from 0.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    public Task<ReplayFrame> ReadAsync(int index, CancellationToken cancellationToken) => Task.Run(() => Read(index), cancellationToken);

    /// <summary>Reads the frame of a step.</summary>
    /// <remarks>
    /// <para>Purpose: Builds both boards with every side visible, and the animation with its sight lines and hexes lost without a fight.</para>
    /// <para>When to use: On a worker, for each step that is shown.</para>
    /// <para>Expected outcome: The frame, from the cache when it is there.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for a damaged step. <see cref="ArgumentOutOfRangeException"/> for a step that does not exist.</para>
    /// </remarks>
    /// <param name="step">The step, from 0.</param>
    public ReplayFrame Read(int step)
    {
        if (_cache.Find(step) is { } hit)
        {
            return hit;
        }

        ReplayFrame frame = Build(step);
        _cache.Add(step, frame);
        return frame;
    }

    /// <summary>Builds a frame without the cache.</summary>
    /// <remarks>
    /// <para>Purpose: The work of a read.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: A frame.</para>
    /// <para>Exceptions: As <see cref="Read"/>.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    private ReplayFrame Build(int index)
    {
        ImmutableArray<TimelineStep> steps = _recording.Steps;
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, steps.Length);
        RecordingStep step = _recording.ReadStep(steps[index], _map);
        RecordingTurn turn = step.Turn;
        return ReplayFrameBuilder.Build(new ReplayFrameInput
        {
            Map = _map,
            Step = step.Step,
            View = turn.View,
            ViewBefore = turn.ViewBefore,
            Playback = turn.Playback,
            Sights = turn.Sights,
            LostHexes = turn.LostHexes,
            Mercenaries = turn.Mercenaries,
            PlaysTurn = step.PlaysTurn,
            Battle = step.Battle is { } beat ? new BattleFrame(beat.View, beat.ViewBefore, beat.Playback) : null,
            BattleEnd = EndOf(step.BattleEnd),
            OwnBattleEnd = EndOf(step.OwnBattleEnd),
            Observing = true,
        });
    }

    /// <summary>Hands on a recorded battle's end, or null.</summary>
    /// <param name="end">The recorded end.</param>
    private static BattleEndFrame? EndOf(RecordedBattleEnd? end) => end is null ? null : new BattleEndFrame(end.View, end.Playback, end.EndReason);
}
