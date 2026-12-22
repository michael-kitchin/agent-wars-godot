using System.Threading.Channels;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;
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
    /// <summary>The open match file.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the only connection to it.</para>
    /// <para>When to use: Only on the writer loop, except for its path.</para>
    /// <para>Expected outcome: Closed when the loop ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchFile _file;

    /// <summary>The map of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The tables look up terrain and cities in it.</para>
    /// <para>When to use: By each write.</para>
    /// <para>Expected outcome: Never changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameMap _map;

    /// <summary>The requests for the writer loop.</summary>
    /// <remarks>
    /// <para>Purpose: Puts wakes, flushes and copies in one order.</para>
    /// <para>When to use: Written from any thread and read only by the loop.</para>
    /// <para>Expected outcome: Closed by <see cref="DisposeAsync"/>, or when the loop fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<Request> _requests = Channel.CreateUnbounded<Request>(new UnboundedChannelOptions { SingleReader = true });

    /// <summary>The running writer loop.</summary>
    /// <remarks>
    /// <para>Purpose: Lets disposal wait for the last write.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Completes after the file is closed, and never fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Task _loop;

    /// <summary>The newest state that is not written yet, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the memory and the work small when turns are faster than writes.</para>
    /// <para>When to use: Set by <see cref="Store"/> and taken by the loop, which puts it back after a failed write.</para>
    /// <para>Expected outcome: At most one state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly StoreQueue _pending = new();

    /// <summary>Whether the present backlog was logged.</summary>
    /// <remarks>
    /// <para>Purpose: Gives one line for each time the writer falls behind, and not one for each step.</para>
    /// <para>When to use: Set by <see cref="Append"/> and cleared by the loop once few steps wait.</para>
    /// <para>Expected outcome: False while the writer keeps up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _backlogLogged;

    /// <summary>One while a wake is in the queue.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a burst of stores add one queue entry and not one each.</para>
    /// <para>When to use: Set by <see cref="Wake"/> and cleared by the loop before it looks at the slot.</para>
    /// <para>Expected outcome: Zero or one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _wakePending;

    /// <summary>One after the first call to <see cref="DisposeAsync"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a second disposal do nothing and a late store be dropped.</para>
    /// <para>When to use: By <see cref="Store"/> and <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Zero or one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _disposed;

    /// <summary>The reason that the loop itself failed, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Gives later callers the cause and not only that the file is closed.</para>
    /// <para>When to use: Set once by the loop before it closes the queue.</para>
    /// <para>Expected outcome: Null for a healthy writer, also after a failed write.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchStorageException? _fatal;

    /// <summary>Starts the writer loop on an open file.</summary>
    /// <remarks>
    /// <para>Purpose: Takes over the file and its connection.</para>
    /// <para>When to use: By <see cref="CreateAsync"/>.</para>
    /// <para>Expected outcome: A running loop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The file, already set up.</param>
    /// <param name="map">The loaded map.</param>
    private readonly Autosaver? _autosaver;

    /// <summary>Takes over an open file and starts its writer.</summary>
    /// <remarks>
    /// <para>Purpose: Both <see cref="CreateAsync"/> and <see cref="OpenAsync"/> end here.</para>
    /// <para>When to use: Only by those two.</para>
    /// <para>Expected outcome: The writer runs until the database is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchDatabase(MatchFile file, GameMap map, Autosaver? autosaver)
    {
        _file = file;
        _map = map;
        _autosaver = autosaver;
        _loop = Task.Run(RunAsync);
    }

    /// <summary>Gets the path of the match file.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player and the tests where the file is.</para>
    /// <para>When to use: Any time.</para>
    /// <para>Expected outcome: The path of a file made by <see cref="CreateAsync"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string FilePath => _file.FilePath;

    /// <summary>Creates the file with every table, the hexes and the fixed keys.</summary>
    /// <remarks>
    /// <para>Purpose: Does the slow work on the thread pool and starts the writer.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: A database with an empty file. A file that was created before a failure is closed and deleted, and no other file is touched.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The folder or the file cannot be made.</exception>
    /// <param name="folder">The folder for match files. It is made when it is missing.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="cancellationToken">Prevents a creation that has not begun. One that is running is finished.</param>
    /// <param name="autosaves">The folder for automatic saves, or null for none.</param>
    public static Task<MatchDatabase> CreateAsync(string folder, GameMap map, CancellationToken cancellationToken, AutosaveFolder? autosaves = null)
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
                    var database = new MatchDatabase(file, map, autosaves is null ? null : new Autosaver(autosaves, null));
                    GameLog.Info("Match database ready at {0}", file.FilePath);
                    return database;
                }
                catch (Exception exception)
                {
                    GameLog.Error(exception, "Could not create the tables of {0}", file.FilePath);
                    string path = file.FilePath;
                    file.Dispose();
                    MatchFileBackup.DeleteQuietly(path);
                    throw;
                }
            },
            cancellationToken);
    }

    /// <summary>Opens the file of a saved match and reads its state through the same connection.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a match go on in its own file, with no gap between the read and the first write in which another program could take the file.</para>
    /// <para>When to use: When a match is loaded, on the path that <see cref="MatchFileCopy.PrepareAsync"/> gave.</para>
    /// <para>Expected outcome: The database, which holds the exclusive lock and writes states like one made by <see cref="CreateAsync"/>, and the state that the file holds. The file is never created.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> with a <see cref="MatchStorageException.Problem"/> for a file that fails a check, and <see cref="OperationCanceledException"/> when cancelled. No message holds the path.</para>
    /// </remarks>
    /// <param name="path">The path of the match file.</param>
    /// <param name="map">The map the match was played on.</param>
    /// <param name="cancellationToken">Cancels the open.</param>
    /// <param name="autosaves">The folder for automatic saves, or null for none. The loaded step counts as saved already.</param>
    public static Task<(MatchDatabase Database, MatchState State)> OpenAsync(string path, GameMap map, CancellationToken cancellationToken, AutosaveFolder? autosaves = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Opening a match database for map {0}", map.Profile.Id);
        return Task.Run(
            () =>
            {
                MatchFile file = MatchFile.OpenWrite(path);
                try
                {
                    MatchFileChecks.Check(file.Connection, map);
                    MatchState state = MatchTables.ReadAll(file, map);
                    var database = new MatchDatabase(file, map, autosaves is null ? null : new Autosaver(autosaves, state));
                    GameLog.Info("Match database reopened at turn {0}", state.TurnNumber);
                    return (database, state);
                }
                catch
                {
                    file.Dispose();
                    throw;
                }
            },
            cancellationToken);
    }

    /// <summary>Gives the writer the state of a turn and returns at once.</summary>
    /// <remarks>
    /// <para>Purpose: Never makes the host wait for the disk.</para>
    /// <para>When to use: After each turn, and for the opening and the end.</para>
    /// <para>Expected outcome: The state waits in a single slot, replacing an older waiting state. After disposal the state is logged and dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

        _pending.Keep(state);
        Wake();
    }

    /// <inheritdoc />
    public void Append(MatchStep recorded)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        GameLog.Debug("Appending the step of turn {0} for {1}", recorded.State.TurnNumber, FilePath);
        if (Volatile.Read(ref _disposed) != 0)
        {
            GameLog.Error(new ObjectDisposedException(nameof(MatchDatabase)), "Turn {0} was dropped because {1} is closed", recorded.State.TurnNumber, FilePath);
            return;
        }

        int waiting = _pending.Append(recorded);
        if (waiting > BacklogWarning && !_backlogLogged)
        {
            _backlogLogged = true;
            GameLog.Error(new MatchStorageException("The match file falls behind."), "{0} steps wait to be written to {1}, and none is dropped", waiting, FilePath);
        }

        Wake();
    }

    /// <summary>Gives tests a way to make a step fail after its rows were written.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a step is atomic and that a failed step waits.</para>
    /// <para>When to use: Only by tests.</para>
    /// <para>Expected outcome: The hook runs inside each step's transaction before its commit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal Action<MatchStep>? BeforeCommit
    {
        set => _file.BeforeCommit = value;
    }

    /// <summary>How many steps may wait before the log says so.</summary>
    /// <remarks>
    /// <para>Purpose: A session waits for room long before this, so so many steps wait only while the writes fail.</para>
    /// <para>When to use: By <see cref="Append"/> and the loop.</para>
    /// <para>Expected outcome: One Error line for each backlog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int BacklogWarning = 50;

    /// <summary>How many steps may wait while the session goes on.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds what a program that stops without closing can lose. A step takes some hundredths of a second to write, and a match of scripted sides plays a turn faster than that.</para>
    /// <para>When to use: By <see cref="WaitForRoomAsync"/>.</para>
    /// <para>Expected outcome: A match at a person's pace never waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int WaitingSteps = 4;

    /// <summary>Waits until few steps are still to be written.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a fast match from running far ahead of its file.</para>
    /// <para>When to use: After each step, on the session's loop.</para>
    /// <para>Expected outcome: Completes at once when at most four steps wait, when the last write failed or when the writer has stopped.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public Task WaitForRoomAsync(CancellationToken cancellationToken)
    {
        GameLog.Trace("Waiting for room in the queue of {0}", FilePath);
        return _pending.WhenAtMostAsync(WaitingSteps).WaitAsync(cancellationToken);
    }

    /// <summary>Waits until every earlier request has run.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the file hold the newest state before the caller reads or copies it.</para>
    /// <para>When to use: Before reading the file, and at the end of a match.</para>
    /// <para>Expected outcome: Finishes after the waiting state is written. Cancelling stops the wait, and a running write is completed.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The write failed, or the writer has failed.</exception>
    /// <param name="cancellationToken">Stops the wait.</param>
    public async Task FlushAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Flushing {0}", FilePath);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(new Request(null, done, null));
        await done.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Saves a copy of the file.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a file that can be read while the match runs, because a second connection to the locked file could not read it.</para>
    /// <para>When to use: When the player saves the match.</para>
    /// <para>Expected outcome: Flushes, then on the writer loop copies from the writer's own connection to <c>{target}.{GUID}.partial</c>, closes it and moves it over the target. A failed copy deletes only its own partial file and leaves an older target as it was.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The write or the copy failed, or the target is the match file itself.</exception>
    /// <param name="targetPath">Where the copy goes.</param>
    /// <param name="cancellationToken">Stops the wait. A running copy is completed.</param>
    public async Task SaveCopyAsync(string targetPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(targetPath);
        GameLog.Debug("Saving a copy of {0}", FilePath);
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(Path.GetFullPath(targetPath), Path.GetFullPath(FilePath), comparison))
        {
            throw new MatchStorageException("A copy cannot replace the match file itself.");
        }

        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(new Request(targetPath, done, null));
        await done.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads the recorded steps while the match file is open.</summary>
    /// <remarks>
    /// <para>Purpose: The file is locked while the match runs, so a replay reads through the writer's own connection.</para>
    /// <para>When to use: For each replay step, from any thread.</para>
    /// <para>Expected outcome: Runs <paramref name="read"/> on the writer loop after the waiting steps are written, with a reader that borrows the connection and must not be kept. An exception from the read faults only the returned task.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The writer is closed, or a write that the read waited for failed.</exception>
    /// <typeparam name="T">The type of what the read returns.</typeparam>
    /// <param name="read">The read, which runs on the writer loop and so must be quick.</param>
    /// <param name="cancellationToken">Stops the wait. A running read is completed.</param>
    public async Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        GameLog.Trace("Reading recorded steps of {0}", FilePath);
        T? result = default;
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(new Request(null, done, connection =>
        {
            using MatchRecordReader reader = MatchRecordReader.Over(connection);
            result = read(reader);
        }));
        await done.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        return result!;
    }

    /// <summary>Runs what is left, writes the waiting state and closes the file.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the file complete and unlocked.</para>
    /// <para>When to use: When the match is over.</para>
    /// <para>Expected outcome: A second call does nothing. A failed write is logged and not thrown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
    /// <remarks>
    /// <para>Purpose: Wakes the loop once for any number of stores.</para>
    /// <para>When to use: By <see cref="Store"/>.</para>
    /// <para>Expected outcome: At most one wake request waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Wake()
    {
        if (Interlocked.Exchange(ref _wakePending, 1) == 0 && !_requests.Writer.TryWrite(new Request(null, null, null)))
        {
            Volatile.Write(ref _wakePending, 0);
            GameLog.Error(_fatal ?? new MatchStorageException($"The match file {FilePath} is closed."), "A turn was not written because the writer has stopped");
        }
    }

    /// <summary>Puts a request in the queue, or throws when the writer is closed.</summary>
    /// <remarks>
    /// <para>Purpose: Nobody may wait forever on a closed writer.</para>
    /// <para>When to use: By <see cref="FlushAsync"/> and <see cref="SaveCopyAsync"/>.</para>
    /// <para>Expected outcome: The request is queued.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The writer failed or is closed.</exception>
    /// <param name="request">The request.</param>
    private void Enqueue(Request request)
    {
        if (!_requests.Writer.TryWrite(request))
        {
            throw _fatal ?? new MatchStorageException($"The match file {FilePath} is closed.");
        }
    }

    /// <summary>The loop that owns the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Runs every request in order. If the loop itself fails, every waiting caller gets the error, and later callers too.</para>
    /// <para>When to use: Started once, by the constructor.</para>
    /// <para>Expected outcome: Ends when the queue is closed and empty, with the file closed.</para>
    /// <para>Exceptions: None escape.</para>
    /// </remarks>
    private async Task RunAsync()
    {
        Request? current = null;
        try
        {
            await foreach (Request request in _requests.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                current = request;
                Handle(request);
            }

            Exception? last = WriteWaiting();
            if (last is not null)
            {
                GameLog.Error(last, "The last state of {0} could not be written", FilePath);
                int[] turns = _pending.WaitingTurns();
                if (turns.Length > 0)
                {
                    GameLog.Error(last, "{0} steps of {1} were not written, for turns {2}", turns.Length, FilePath, string.Join(", ", turns));
                }
            }
        }
        catch (Exception exception)
        {
            // No filter here: a caller whose request never completes would wait forever.
            GameLog.Error(exception, "The writer of {0} failed", FilePath);
            _fatal = new MatchStorageException($"The writer of the match file {FilePath} failed: {exception.Message}", exception);
            _requests.Writer.TryComplete(exception);
            current?.Done?.TrySetException(_fatal);
            while (_requests.Reader.TryRead(out Request? pending))
            {
                pending.Done?.TrySetException(_fatal);
            }
        }
        finally
        {
            _pending.Failed();
            _file.Dispose();
        }
    }

    /// <summary>Runs one request on the loop.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the waiting state first, then does what the request asks.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The request's caller is completed, with an error when the write or copy failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private void Handle(Request request)
    {
        Volatile.Write(ref _wakePending, 0);
        Exception? failure = WriteWaiting();
        if (failure is null)
        {
            _autosaver?.Save(target => MatchFileBackup.Copy(_file.Connection, target));
        }

        if (request.Done is null)
        {
            return;
        }

        if (failure is null && request.CopyTarget is not null)
        {
            failure = MatchFileBackup.Copy(_file.Connection, request.CopyTarget);
        }

        if (failure is null && request.Read is not null)
        {
            RunRead(request);
            return;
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

    /// <summary>Runs a read of the records and completes its caller.</summary>
    /// <remarks>
    /// <para>Purpose: A read that throws faults only its own task and never stops the loop.</para>
    /// <para>When to use: By <see cref="Handle"/>, after the waiting steps were written.</para>
    /// <para>Expected outcome: The caller's task completes, with the read's exception when it threw. A database exception is wrapped, because its text can quote a path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request that holds a read and a completion.</param>
    private void RunRead(Request request)
    {
        try
        {
            request.Read!(_file.Connection);
            request.Done!.TrySetResult();
        }
        catch (SqliteException exception)
        {
            GameLog.Error(exception, "A read of the records failed ({0})", exception.GetType().Name);
            request.Done!.TrySetException(new MatchStorageException($"The records of the match file could not be read ({exception.GetType().Name})."));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            request.Done!.TrySetException(exception);
        }
    }

    /// <summary>Writes the waiting state, if any.</summary>
    /// <remarks>
    /// <para>Purpose: A failed write rolls back, is logged with the file and the turn, and puts its state back unless a newer one waits. It is not tried again by itself.</para>
    /// <para>When to use: By <see cref="Handle"/> and at the end of the loop.</para>
    /// <para>Expected outcome: Null when there was nothing to write or the write worked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Exception? WriteWaiting()
    {
        while (_pending.Head() is { } step)
        {
            try
            {
                MatchTables.Replace(_file, _map, step.State, step);
                _pending.Done();
                _autosaver?.Written(step);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // The step stays at the head, and the next wake, flush, copy or close tries it again.
                _pending.Failed();
                GameLog.Error(exception, "Turn {0} could not be written to {1}", step.State.TurnNumber, FilePath);
                return exception;
            }
        }

        if (_pending.StepCount <= BacklogWarning)
        {
            _backlogLogged = false;
        }

        MatchState? state = _pending.TakeState();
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
            _pending.Return(state);
            return exception;
        }
    }

    /// <summary>One request for the loop.</summary>
    /// <remarks>
    /// <para>Purpose: A wake has no field, a flush has a completion, a copy has a target and a completion, and a read has a delegate and a completion.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: A plain record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="CopyTarget">The path of a copy, or null.</param>
    /// <param name="Done">Completes the caller, or null for a wake.</param>
    /// <param name="Read">A read of the records on the writer's connection, or null.</param>
    private sealed record Request(string? CopyTarget, TaskCompletionSource? Done, Action<SqliteConnection>? Read);
}
