using System.Collections.Immutable;
using AgentWars.Core.Timelines;

namespace AgentWars.Presentation.Replay;

/// <summary>Gives the replay player its frames, one step at a time.</summary>
/// <remarks>
/// <para>Purpose: The Electron recording reads its frames from a file in this process, and the replay of the port's own match reads them from the host. The player asks the same question of both.</para>
/// <para>When to use: By the replay player. An implementation reads on a worker and never blocks the caller.</para>
/// <para>Expected outcome: A frame for each step, where a step is an index into <see cref="Steps"/>.</para>
/// <para>Exceptions: A read that fails ends its task in a fault, which the player shows as a failed step.</para>
/// </remarks>
public interface IReplayFrameSource
{
    /// <summary>Gets the steps of the timeline, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The panel counts them, and each frame is read by its place here.</para>
    /// <para>When to use: After the source is ready.</para>
    /// <para>Expected outcome: A fixed list of turns and battle beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ImmutableArray<TimelineStep> Steps { get; }

    /// <summary>Reads the frame of a step.</summary>
    /// <remarks>
    /// <para>Purpose: The player needs one frame at a time.</para>
    /// <para>When to use: When the player wants a step it does not hold.</para>
    /// <para>Expected outcome: A task that ends with the frame.</para>
    /// <para>Exceptions: The task faults when the frame cannot be read.</para>
    /// </remarks>
    /// <param name="index">The index into <see cref="Steps"/>.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    Task<ReplayFrame> ReadAsync(int index, CancellationToken cancellationToken);
}
