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
/// <para>Expected outcome: A frame for each step. A damaged turn throws the recording's exception, which the client shows as "That turn could not be loaded."</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public sealed class ReplayFrames : IReplayFrameSource
{
    /// <summary>How many frames the cache keeps.</summary>
    private const int CacheSize = 8;

    /// <summary>The recording.</summary>
    private readonly MatchRecording _recording;

    /// <summary>The map.</summary>
    private readonly GameMap _map;

    /// <summary>The cached frames, the oldest first.</summary>
    private readonly List<(int Step, ReplayFrame Frame)> _cache = [];

    /// <summary>Guards the cache, because a preview and a step can overlap.</summary>
    private readonly object _lock = new();

    /// <summary>Creates the frames of a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Joins a recording with the map it is drawn on.</para>
    /// <para>When to use: After the map is loaded and <see cref="MatchRecording.CheckMap"/> passed.</para>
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

    /// <summary>The steps of the recording, one for each turn.</summary>
    /// <remarks>
    /// <para>Purpose: The label, the slider and the step field read them.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: The recording's turns, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TimelineStep> Steps => [.. _recording.Turns.Select(turn => new TimelineStep(turn, null, 0))];

    /// <summary>Reads the frame of a step on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: The player asks every frame source the same way.</para>
    /// <para>When to use: When the player wants a step it does not hold.</para>
    /// <para>Expected outcome: A task that ends with the frame, or faults as <see cref="Read"/> does.</para>
    /// <para>Exceptions: The task faults with <see cref="RecordingException"/> for a damaged turn and <see cref="ArgumentOutOfRangeException"/> for a step that does not exist.</para>
    /// </remarks>
    /// <param name="index">The step, from 0.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    public Task<ReplayFrame> ReadAsync(int index, CancellationToken cancellationToken) => Task.Run(() => Read(index), cancellationToken);

    /// <summary>Reads the frame of a step.</summary>
    /// <remarks>
    /// <para>Purpose: Builds both boards with every side visible, and the animation with its sight lines and hexes lost without a fight.</para>
    /// <para>When to use: On a worker, for each step that is shown.</para>
    /// <para>Expected outcome: The frame, from the cache when it is there.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for a damaged turn. <see cref="ArgumentOutOfRangeException"/> for a step that does not exist.</para>
    /// </remarks>
    /// <param name="step">The step, from 0.</param>
    public ReplayFrame Read(int step)
    {
        lock (_lock)
        {
            int at = _cache.FindIndex(entry => entry.Step == step);
            if (at >= 0)
            {
                (int Step, ReplayFrame Frame) hit = _cache[at];
                _cache.RemoveAt(at);
                _cache.Add(hit);
                return hit.Frame;
            }
        }

        ReplayFrame frame = Build(step);
        lock (_lock)
        {
            _cache.RemoveAll(entry => entry.Step == step);
            _cache.Add((step, frame));
            if (_cache.Count > CacheSize)
            {
                _cache.RemoveAt(0);
            }
        }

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
    private ReplayFrame Build(int step)
    {
        RecordingTurn turn = _recording.ReadTurn(step, _map);
        return ReplayFrameBuilder.Build(new ReplayFrameInput
        {
            Map = _map,
            Step = new TimelineStep(turn.TurnNumber, null, 0),
            View = turn.View,
            ViewBefore = turn.ViewBefore,
            Playback = turn.Playback,
            Sights = turn.Sights,
            LostHexes = turn.LostHexes,
            Mercenaries = turn.Mercenaries,
            Observing = true,
        });
    }
}
