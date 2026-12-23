using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Storage;

/// <summary>Lists the saved matches in the matches folder, newest first.</summary>
/// <remarks>
/// <para>Purpose: The Load panel shows the newest few, and Continue opens the newest unfinished one. Both read the same files the same way.</para>
/// <para>When to use: On a worker thread, because each file is opened to read its header.</para>
/// <para>Expected outcome: Only readable files directly in the folder with the extension <c>.sqlite</c> or <c>.agentwars</c> are listed. The <c>autosaves</c> folder is left out, a file that cannot be read (including the running match's own file) is skipped, and a log line names the problem and never the path.</para>
/// <para>Exceptions: None. A missing or unreadable folder gives an empty list.</para>
/// </remarks>
public static class SavedMatchFiles
{
    /// <summary>The extensions of saved matches, compared without regard to case.</summary>
    private static readonly string[] Extensions = [MatchFileSettings.Extension, ".agentwars"];

    /// <summary>Finds the newest readable files.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the Load panel.</para>
    /// <para>When to use: Each time the panel opens.</para>
    /// <para>Expected outcome: At most <paramref name="count"/> files, newest write first.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null folder.</para>
    /// </remarks>
    /// <param name="matchesFolder">The matches folder.</param>
    /// <param name="count">How many readable files to return at most.</param>
    public static ImmutableArray<SavedMatchFile> Newest(string matchesFolder, int count)
    {
        ArgumentNullException.ThrowIfNull(matchesFolder);
        ImmutableArray<SavedMatchFile>.Builder found = ImmutableArray.CreateBuilder<SavedMatchFile>();
        foreach (SavedMatchFile file in Scan(matchesFolder, int.MaxValue, _ => true))
        {
            found.Add(file);
            if (found.Count >= count)
            {
                break;
            }
        }

        return found.ToImmutable();
    }

    /// <summary>Finds the newest unfinished match among the newest files.</summary>
    /// <remarks>
    /// <para>Purpose: Continue opens it. A limit on the files inspected keeps a folder of many finished matches from making the title screen slow.</para>
    /// <para>When to use: Each time the title screen shows.</para>
    /// <para>Expected outcome: The first readable unfinished file among the newest <paramref name="scanLimit"/> files that passes <paramref name="openable"/>, or null.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null folder.</para>
    /// </remarks>
    /// <param name="matchesFolder">The matches folder.</param>
    /// <param name="scanLimit">How many files to inspect at most, readable or not.</param>
    /// <param name="openable">Tells whether the caller can open a file, such as when its map is installed, or null when every file can be opened.</param>
    public static SavedMatchFile? NewestUnfinished(string matchesFolder, int scanLimit, Func<SavedMatchFile, bool>? openable = null)
    {
        ArgumentNullException.ThrowIfNull(matchesFolder);
        return Scan(matchesFolder, scanLimit, file => !file.Header.IsFinished && (openable?.Invoke(file) ?? true)).FirstOrDefault();
    }

    /// <summary>Walks the files newest first and yields the readable ones that pass a filter.</summary>
    private static IEnumerable<SavedMatchFile> Scan(string folder, int limit, Func<SavedMatchFile, bool> accept)
    {
        foreach ((string path, DateTimeOffset written) in Candidates(folder).Take(limit))
        {
            SavedMatchFile? file = Read(path, written);
            if (file is not null && accept(file))
            {
                yield return file;
            }
        }
    }

    /// <summary>Lists the files that may be saved matches, newest write first.</summary>
    private static IEnumerable<(string Path, DateTimeOffset Written)> Candidates(string folder)
    {
        // A folder that was never made holds no match yet, which is the normal state of a first start and no fault.
        if (!Directory.Exists(folder))
        {
            return [];
        }

        try
        {
            return
            [
                .. Directory.EnumerateFiles(folder)
                    .Where(path => Extensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)))
                    .Select(path => (path, written: new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero)))
                    .OrderByDescending(entry => entry.written)
                    .ThenBy(entry => entry.path, StringComparer.Ordinal),
            ];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Error("The matches folder could not be listed ({0})", exception.GetType().Name);
            return [];
        }
    }

    /// <summary>Reads one file's header, or logs its problem and gives null.</summary>
    private static SavedMatchFile? Read(string path, DateTimeOffset written)
    {
        try
        {
            return new SavedMatchFile(path, written, MatchFileInspector.Inspect(path));
        }
        catch (MatchStorageException exception)
        {
            GameLog.Debug("A saved match was skipped ({0})", exception.Problem?.ToString() ?? "storage");
            return null;
        }
    }
}
