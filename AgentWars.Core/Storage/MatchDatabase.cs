using System.Threading.Channels;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Writes the state of a match to its file in the background.</summary>
/// <remarks>
/// <para>Purpose: Lets the host store each turn without waiting for the disk. One loop owns the connection, and nothing else touches it.</para>
/// <para>When to use: One for each match, made with <see cref="CreateAsync"/> and disposed when the match ends.</para>
/// <para>Expected outcome: Only the newest state waits, so a state that is still waiting when a newer one arrives is skipped. That limits the memory and the work left at the end when turns are faster than writes. A failed write rolls back, is logged, and leaves its state waiting, and the next store, flush or copy writes whatever waits.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> from <see cref="CreateAsync"/>, <see cref="FlushAsync"/> and <see cref="SaveCopyAsync"/>.</para>
/// </remarks>
public sealed class MatchDatabase : IMatchStore, IAsyncDisposable
{
    private readonly MatchFile _file;

    private readonly GameMap _map;

    private readonly Channel<Request> _requests = Channel.CreateUnbounded<Request>(new UnboundedChannelOptions { SingleReader = true });

    private readonly Task _loop;

    private MatchState? _waiting;

    private int _wakePending;

    private int _disposed;

    private MatchStorageException? _fatal;

    /// <summary>Starts the writer loop on an open file.</summary>
    /// <remarks><para>Purpose: Takes over the file and its connection.</para><para>When to use: By <see cref="CreateAsync"/>.</para><para>Expected outcome: A running loop.</para><para>Exceptions: None.</para></remarks>
    /// <param name="file">The file, already set up.</param>
    /// <param name="map">The loaded map.</param>
    private MatchDatabase(MatchFile file, GameMap map)
    {
        _file = file;
        _map = map;
        _loop = Task.Run(RunAsync);
    }

    /// <summary>Gets the path of the match file.</summary>
    /// <remarks><para>Purpose: Tells the player and the tests where the file is.</para><para>When to use: Any time.</para><para>Expected outcome: The path of a file made by <see cref="CreateAsync"/>.</para><para>Exceptions: None.</para></remarks>
    public string FilePath => _file.FilePath;

    /// <summary>Creates the file with every table, the hexes and the fixed keys.</summary>
    /// <remarks>
    /// <para>Purpose: Does the slow work on the thread pool and starts the writer.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: A database with an empty file. A file that was created before a failure is closed and deleted, and no other file is touched.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/>.</para>
    /// </remarks>
    /// <param name="folder">The folder for match files. It is made when it is missing.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="cancellationToken">Stops the wait. A running creation is finished.</param>
    public static Task<MatchDatabase> CreateAsync(string folder, GameMap map, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Creating a match database in {0}", folder);
        return Task.Run(
            () =>
            {
                MatchFile file = MatchFile.Create(folder, TimeProvider.System);
                try
                {
                    MatchTables.Initialize(file, map);
                    var database = new MatchDatabase(file, map);
                    GameLog.Info("Match database ready at {0}", file.FilePath);
                    return database;
                }
                catch
                {
                    string path = file.FilePath;
                    file.Dispose();
                    DeleteQuietly(path);
                    throw;
                }
            },
            cancellationToken);
    }

    /// <summary>Gives the writer the state of a turn and returns at once.</summary>
    /// <remarks><para>Purpose: Never makes the host wait for the disk.</para><para>When to use: After each turn, and for the opening and the end.</para><para>Expected outcome: The state waits in a single slot, replacing an older waiting state. After disposal the state is logged and dropped.</para><para>Exceptions: None.</para></remarks>
    /// <param name="state">The state to keep.</param>
    public void Store(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Storing turn {0} for {1}", state.TurnNumber, FilePath);
        if (Volatile.Read(ref _disposed) != 0)
        {
            GameLog.Error(new ObjectDisposedException(nameof(MatchDatabase)), "Turn {0} was dropped because {1} is closed", state.TurnNumber, FilePath);
            return;
        }

        Volatile.Write(ref _waiting, state);
        Wake();
    }

    /// <summary>Waits until every earlier request has run.</summary>
    /// <remarks><para>Purpose: Makes the file hold the newest state before the caller reads or copies it.</para><para>When to use: Before reading the file, and at the end of a match.</para><para>Expected outcome: Finishes after the waiting state is written. Cancelling stops the wait, and a running write is completed.</para><para>Exceptions: <see cref="MatchStorageException"/> when the write fails or the writer has failed.</para></remarks>
    /// <param name="cancellationToken">Stops the wait.</param>
    public async Task FlushAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Flushing {0}", FilePath);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(new Request(null, done));
        await done.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Saves a copy of the file.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a file that can be read while the match runs, because a second connection to the locked file could not read it.</para>
    /// <para>When to use: When the player saves the match.</para>
    /// <para>Expected outcome: Flushes, then on the writer loop copies from the writer's own connection to <c>{target}.{GUID}.partial</c>, closes it and moves it over the target. A failed copy deletes only its own partial file and leaves an older target as it was.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/>, also for the match's own path.</para>
    /// </remarks>
    /// <param name="targetPath">Where the copy goes.</param>
    /// <param name="cancellationToken">Stops the wait. A running copy is completed.</param>
    public async Task SaveCopyAsync(string targetPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(targetPath);
        GameLog.Debug("Saving a copy of {0} to {1}", FilePath, targetPath);
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(Path.GetFullPath(targetPath), Path.GetFullPath(FilePath), comparison))
        {
            throw new MatchStorageException($"A copy cannot replace the match file {FilePath} itself.");
        }

        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(new Request(targetPath, done));
        await done.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Runs what is left, writes the waiting state and closes the file.</summary>
    /// <remarks><para>Purpose: Leaves the file complete and unlocked.</para><para>When to use: When the match is over.</para><para>Expected outcome: A second call does nothing. A failed write is logged and not thrown.</para><para>Exceptions: None.</para></remarks>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        GameLog.Info("Closing the match database {0}", FilePath);
        _requests.Writer.TryComplete();
        await _loop.ConfigureAwait(false);
    }

    /// <summary>Asks the loop to look at the waiting slot.</summary>
    /// <remarks><para>Purpose: Wakes the loop once for any number of stores.</para><para>When to use: By <see cref="Store"/>.</para><para>Expected outcome: At most one wake request waits.</para><para>Exceptions: None.</para></remarks>
    private void Wake()
    {
        if (Interlocked.Exchange(ref _wakePending, 1) == 0 && !_requests.Writer.TryWrite(new Request(null, null)))
        {
            Volatile.Write(ref _wakePending, 0);
        }
    }

    /// <summary>Puts a request in the queue, or throws when the writer is closed.</summary>
    /// <remarks><para>Purpose: Nobody may wait forever on a closed writer.</para><para>When to use: By <see cref="FlushAsync"/> and <see cref="SaveCopyAsync"/>.</para><para>Expected outcome: The request is queued.</para><para>Exceptions: <see cref="MatchStorageException"/> when the writer failed or is closed.</para></remarks>
    /// <param name="request">The request.</param>
    private void Enqueue(Request request)
    {
        if (!_requests.Writer.TryWrite(request))
        {
            throw _fatal ?? new MatchStorageException($"The match file {FilePath} is closed.");
        }
    }

    /// <summary>The loop that owns the connection.</summary>
    /// <remarks><para>Purpose: Runs every request in order. If the loop itself fails, every waiting caller gets the error, and later callers too.</para><para>When to use: Started once, by the constructor.</para><para>Expected outcome: Ends when the queue is closed and empty, with the file closed.</para><para>Exceptions: None escape.</para></remarks>
    private async Task RunAsync()
    {
        try
        {
            await foreach (Request request in _requests.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                Handle(request);
            }

            Exception? last = WriteWaiting();
            if (last is not null)
            {
                GameLog.Error(last, "The last state of {0} could not be written", FilePath);
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Error(exception, "The writer of {0} failed", FilePath);
            _fatal = new MatchStorageException($"The writer of the match file {FilePath} failed: {exception.Message}", exception);
            _requests.Writer.TryComplete(exception);
            while (_requests.Reader.TryRead(out Request? pending))
            {
                pending.Done?.TrySetException(_fatal);
            }
        }
        finally
        {
            _file.Dispose();
        }
    }

    /// <summary>Runs one request on the loop.</summary>
    /// <remarks><para>Purpose: Writes the waiting state first, then does what the request asks.</para><para>When to use: By <see cref="RunAsync"/>.</para><para>Expected outcome: The request's caller is completed, with an error when the write or copy failed.</para><para>Exceptions: None.</para></remarks>
    /// <param name="request">The request.</param>
    private void Handle(Request request)
    {
        Volatile.Write(ref _wakePending, 0);
        Exception? failure = WriteWaiting();
        if (request.Done is null)
        {
            return;
        }

        if (failure is null && request.CopyTarget is not null)
        {
            failure = Copy(request.CopyTarget);
        }

        if (failure is null)
        {
            request.Done.TrySetResult();
        }
        else
        {
            request.Done.TrySetException(failure as MatchStorageException ?? new MatchStorageException($"Could not write the match file {FilePath}: {failure.Message}", failure));
        }
    }

    /// <summary>Writes the waiting state, if any.</summary>
    /// <remarks><para>Purpose: A failed write rolls back, is logged with the file and the turn, and puts its state back unless a newer one waits. It is not tried again by itself.</para><para>When to use: By <see cref="Handle"/> and at the end of the loop.</para><para>Expected outcome: Null when there was nothing to write or the write worked.</para><para>Exceptions: None.</para></remarks>
    private Exception? WriteWaiting()
    {
        MatchState? state = Interlocked.Exchange(ref _waiting, null);
        if (state is null)
        {
            return null;
        }

        try
        {
            MatchTables.Replace(_file, _map, state);
            return null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Error(exception, "Turn {0} could not be written to {1}", state.TurnNumber, FilePath);
            Interlocked.CompareExchange(ref _waiting, state, null);
            return exception;
        }
    }

    /// <summary>Copies the file from the writer's own connection.</summary>
    /// <remarks><para>Purpose: Makes the copy at a partial name and moves it over the target, so a reader never sees half a file.</para><para>When to use: By <see cref="Handle"/>.</para><para>Expected outcome: Null on success. A failure deletes only the partial file.</para><para>Exceptions: None.</para></remarks>
    /// <param name="target">The path of the copy.</param>
    private MatchStorageException? Copy(string target)
    {
        string partial = $"{target}.{Guid.NewGuid():N}.partial";
        try
        {
            using (var destination = new SqliteConnection(MatchFile.ConnectionString(partial, "ReadWriteCreate")))
            {
                destination.Open();
                _file.Connection.BackupDatabase(destination);
            }

            File.Move(partial, target, overwrite: true);
            GameLog.Info("Saved a copy of {0} to {1}", FilePath, target);
            return null;
        }
        catch (Exception exception) when (exception is SqliteException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            GameLog.Error(exception, "Could not copy {0} to {1}", FilePath, target);
            DeleteQuietly(partial);
            return new MatchStorageException($"Could not save a copy of the match file {FilePath} to {target}: {exception.Message}", exception);
        }
    }

    /// <summary>Deletes a file that this code made, and ignores a failure.</summary>
    /// <remarks><para>Purpose: Cleans up a partial copy or an unfinished file.</para><para>When to use: Only for a file that this code created.</para><para>Expected outcome: The file is gone, or left if it cannot be deleted.</para><para>Exceptions: None.</para></remarks>
    /// <param name="path">The path to delete.</param>
    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Error(exception, "Could not delete {0}", path);
        }
    }

    /// <summary>One request for the loop.</summary>
    /// <remarks><para>Purpose: A wake has neither field, a flush has a completion, and a copy has both.</para><para>When to use: By the methods above.</para><para>Expected outcome: A plain record.</para><para>Exceptions: None.</para></remarks>
    /// <param name="CopyTarget">The path of a copy, or null.</param>
    /// <param name="Done">Completes the caller, or null for a wake.</param>
    private sealed record Request(string? CopyTarget, TaskCompletionSource? Done);
}
