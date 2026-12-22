using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;

namespace AgentWars.Host.Saving;

/// <summary>Opens a saved match so that a session can go on with it.</summary>
/// <remarks>
/// <para>Purpose: Joins the steps of a load: prepare the copy, inspect it, load the map the header names, open the file for writing, and prepare the state.</para>
/// <para>When to use: By the console's load and by the client's load.</para>
/// <para>Expected outcome: An <see cref="OpenedMatch"/>, or a <see cref="MatchStorageException"/> with a problem whose sentence a player can read. No path is put into a message or a log line.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/>, <see cref="ArgumentException"/> for a seat that may not be handed over, and <see cref="OperationCanceledException"/>.</para>
/// </remarks>
public static class SavedMatch
{
    /// <summary>Opens a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a session everything it needs from a file.</para>
    /// <para>When to use: Once per load.</para>
    /// <para>Expected outcome: The database is open and holds the lock. A copy that was made for the load is deleted when the load fails, and the database is disposed.</para>
    /// <para>Exceptions: As the class describes.</para>
    /// </remarks>
    /// <param name="request">What the load asks for.</param>
    /// <param name="cancellationToken">Cancels the load.</param>
    public static async Task<OpenedMatch> OpenAsync(MatchLoadRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        GameLog.Debug("Opening a saved match");
        string prepared = await MatchFileCopy.PrepareAsync(request.Path, request.MatchesFolder, cancellationToken).ConfigureAwait(false);
        bool copied = !string.Equals(prepared, request.Path, StringComparison.Ordinal);
        try
        {
            MatchFileHeader header = MatchFileInspector.Inspect(prepared);
            GameMap map = LoadMap(request, header.MapId);
            (int OpenTurn, MatchState Before)? earlier = LoadedBirths.ReadBefore(prepared, map);
            (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(prepared, map, cancellationToken, request.Autosaves).ConfigureAwait(false);
            try
            {
                return new OpenedMatch(map, database, LoadedStates.Prepare(map, state, request.AiSeats, request.HumanSeats), header) { Handed = [.. request.AiSeats, .. request.HumanSeats], IsCopy = copied, TurnBefore = earlier is { } prior && prior.OpenTurn == state.TurnNumber ? prior.Before : null };
            }
            catch
            {
                await database.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }
        catch
        {
            if (copied)
            {
                DeleteQuietly(prepared);
            }

            throw;
        }
    }

    /// <summary>Gives the folder that a match's files go to.</summary>
    /// <remarks>
    /// <para>Purpose: The client names a folder with <c>matches=</c> or uses the default one, and a load needs the same folder as a new match.</para>
    /// <para>When to use: Before a load by the client.</para>
    /// <para>Expected outcome: The chosen folder, or the default one under the local application data folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chosen">The folder that the player named, or null.</param>
    public static string FolderOf(string? chosen) => chosen ?? Runner.MatchesFolder.Default();

    /// <summary>Loads the map of the file through the caller's loader.</summary>
    /// <remarks>
    /// <para>Purpose: The loader's own text names a folder, which no message or log line may hold.</para>
    /// <para>When to use: After the header was read.</para>
    /// <para>Expected outcome: The map.</para>
    /// <para>Exceptions: A storage exception with the problem <see cref="MatchFileProblem.UnknownMap"/>.</para>
    /// </remarks>
    private static GameMap LoadMap(MatchLoadRequest request, string mapId)
    {
        try
        {
            return request.LoadMap(mapId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException and not OutOfMemoryException)
        {
            // The loader's text names its pack folder, so only the type is logged and nothing is chained.
            var failure = new MatchStorageException(MatchFileMessages.For(MatchFileProblem.UnknownMap), MatchFileProblem.UnknownMap);
            GameLog.Error(failure, "The map of a saved match could not be loaded ({0})", exception.GetType().Name);
            throw failure;
        }
    }

    /// <summary>Deletes the copy of a load that failed.</summary>
    /// <remarks>
    /// <para>Purpose: A refused load leaves nothing in the matches folder.</para>
    /// <para>When to use: After the file was closed, and only for a copy.</para>
    /// <para>Expected outcome: The file is gone. One that cannot be deleted stays, and the log names no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The copy.</param>
    internal static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Debug("Could not delete the copy of a match that failed to load ({0})", exception.GetType().Name);
        }
    }
}
