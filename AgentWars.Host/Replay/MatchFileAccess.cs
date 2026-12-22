using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Storage;

namespace AgentWars.Host.Replay;

/// <summary>Gives the process that hosts a match a way to save a copy of it and to read its steps.</summary>
/// <remarks>
/// <para>Purpose: The match file is locked while the match runs, and no client message may carry a path, so the host player's own process saves and replays through this handle.</para>
/// <para>When to use: By the client that plays or hosts the match, for the game menu's Save game and for the replay of a finished match.</para>
/// <para>Expected outcome: Calls that go through the file's writer. The handle works until the match object is disposed.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for each call after the database is closed.</para>
/// </remarks>
public sealed class MatchFileAccess
{
    /// <summary>The open match file.</summary>
    private readonly MatchDatabase _database;

    /// <summary>The map of the match.</summary>
    private readonly GameMap _map;

    /// <summary>Wraps the file and the map.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two together for every read.</para>
    /// <para>When to use: By the types that own the database.</para>
    /// <para>Expected outcome: A handle that borrows the database and never disposes it.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="database">The open match file.</param>
    /// <param name="map">The map of the match.</param>
    public MatchFileAccess(MatchDatabase database, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(map);
        _database = database;
        _map = map;
    }

    /// <summary>Saves a copy of the match file.</summary>
    /// <remarks>
    /// <para>Purpose: The game menu's Save game.</para>
    /// <para>When to use: When the player chose a file.</para>
    /// <para>Expected outcome: A complete copy at the path, with the same match id.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the copy fails or the database is closed. Its message holds no path.</para>
    /// </remarks>
    /// <param name="path">Where the copy goes.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    public Task SaveCopyAsync(string path, CancellationToken cancellationToken) => _database.SaveCopyAsync(path, cancellationToken);

    /// <summary>Lists the turns that a replay can show.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a replay.</para>
    /// <para>When to use: When the replay turns on.</para>
    /// <para>Expected outcome: The strategic turns that have a frame.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the read fails or the database is closed.</para>
    /// </remarks>
    /// <param name="cancellationToken">Stops the wait.</param>
    public Task<ImmutableArray<int>> TurnsAsync(CancellationToken cancellationToken) => _database.ReadRecordsAsync(ReplaySteps.Turns, cancellationToken);

    /// <summary>Reads the step of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the replay one picture.</para>
    /// <para>When to use: For each step the replay shows.</para>
    /// <para>Expected outcome: The step, cut to the viewer.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a turn that is not recorded, a failed read or a closed database.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="viewer">Through whose eyes.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    public Task<ReplayStep> StepAsync(int turn, ReplayViewer viewer, CancellationToken cancellationToken) =>
        _database.ReadRecordsAsync(reader => ReplaySteps.Build(reader, _map, turn, viewer), cancellationToken);
}
