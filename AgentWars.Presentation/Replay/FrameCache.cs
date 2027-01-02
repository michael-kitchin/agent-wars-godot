namespace AgentWars.Presentation.Replay;

/// <summary>Keeps the newest few frames of a playback.</summary>
/// <remarks>
/// <para>Purpose: Stepping back and forth should not read and build the same frame again, and a long playback must not keep them all.</para>
/// <para>When to use: One for each frame source. It is safe to use from several threads.</para>
/// <para>Expected outcome: At most <see cref="Size"/> frames, of which the one used longest ago goes first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FrameCache
{
    /// <summary>The frames that are kept.</summary>
    public const int Size = 8;

    /// <summary>The frames, oldest first.</summary>
    private readonly List<(int Step, ReplayFrame Frame)> _frames = [];

    /// <summary>Guards the frames.</summary>
    private readonly object _lock = new();

    /// <summary>Gives a kept frame.</summary>
    /// <remarks>
    /// <para>Purpose: A hit counts as a use.</para>
    /// <para>When to use: Before a frame is read.</para>
    /// <para>Expected outcome: The frame, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public ReplayFrame? Find(int step)
    {
        lock (_lock)
        {
            int at = _frames.FindIndex(entry => entry.Step == step);
            if (at < 0)
            {
                return null;
            }

            (int Step, ReplayFrame Frame) hit = _frames[at];
            _frames.RemoveAt(at);
            _frames.Add(hit);
            return hit.Frame;
        }
    }

    /// <summary>Keeps a frame.</summary>
    /// <remarks>
    /// <para>Purpose: The next visit to the step finds it.</para>
    /// <para>When to use: After a frame was built.</para>
    /// <para>Expected outcome: The frame is the newest kept one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="frame">Its frame.</param>
    public void Add(int step, ReplayFrame frame)
    {
        lock (_lock)
        {
            _frames.RemoveAll(entry => entry.Step == step);
            _frames.Add((step, frame));
            if (_frames.Count > Size)
            {
                _frames.RemoveAt(0);
            }
        }
    }
}
