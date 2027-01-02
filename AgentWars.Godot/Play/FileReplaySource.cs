using System.Collections.Immutable;
using AgentWars.Core.Timelines;
using AgentWars.Core.Maps;
using AgentWars.Host.Replay;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>Gives the replay player the steps of a finished match from the match file of this process.</summary>
/// <remarks>
/// <para>Purpose: After a match has ended the host serves no more requests, but the computer that hosted it still holds the match file open. The replay of every side then reads the file directly, with no fog.</para>
/// <para>When to use: <see cref="LiveReplay"/> makes one when the match is over and this process holds the file.</para>
/// <para>Expected outcome: The list of steps is read once, each step is read on the file writer's loop and built on a worker, and the newest frames are kept.</para>
/// <para>Exceptions: None from the members. A read that fails ends its task in a fault, and a read that starts after the source closed is canceled.</para>
/// </remarks>
internal sealed class FileReplaySource : IOpenedReplaySource
{
    /// <summary>The access to the match file.</summary>
    private readonly MatchFileAccess _files;

    /// <summary>The match's map.</summary>
    private readonly GameMap _map;

    /// <summary>The frames that were read last.</summary>
    private readonly FrameCache _cache = new();

    /// <summary>Whether <see cref="Close"/> was called, after which no read starts.</summary>
    private volatile bool _closed;

    /// <summary>Makes a source over the match file.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the file's access and the map that the boards are made on.</para>
    /// <para>When to use: When replay is turned on over a finished match.</para>
    /// <para>Expected outcome: A source that has read nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="files">The access to the match file.</param>
    /// <param name="map">The match's map.</param>
    public FileReplaySource(MatchFileAccess files, GameMap map)
    {
        _files = files;
        _map = map;
    }

    /// <inheritdoc />
    public ImmutableArray<TimelineStep> Steps { get; private set; } = [];

    /// <inheritdoc />
    public async Task<string?> OpenAsync()
    {
        Steps = await _files.TimelineAsync(CancellationToken.None).ConfigureAwait(false);
        return null;
    }

    /// <inheritdoc />
    public async Task<ReplayFrame> ReadAsync(int index, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_closed)
        {
            throw new OperationCanceledException();
        }

        if (_cache.Find(index) is { } kept)
        {
            return kept;
        }

        ReplayStep step = await _files.StepAsync(Steps[index], cancellationToken).ConfigureAwait(false);
        ReplayFrame frame = ReplayStepFrames.Build(_map, step, null, true);
        _cache.Add(index, frame);
        return frame;
    }

    /// <inheritdoc />
    public void Close() => _closed = true;
}
