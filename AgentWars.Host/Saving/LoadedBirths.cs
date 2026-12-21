using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Saving;

/// <summary>Gives a loaded match the births of the units that its last turn removed.</summary>
/// <remarks>
/// <para>Purpose: The birth ledger keeps the casualties of the last resolved turn, and a loaded match has resolved none, so the first view of a load named its casualties without a record. The file still holds the state that opened the turn before, so the units that are gone since then can be read from it. The open database locks the file, so the frame is read before the database opens.</para>
/// <para>When to use: <see cref="ReadBefore"/> once for each opened file, before the database opens, and <see cref="Seed"/> once for each hosted match that is made from it.</para>
/// <para>Expected outcome: The ledger holds the units that the turn before the open turn removed. A file with no such frame, or one that cannot be read, leaves the ledger empty and the load goes on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LoadedBirths
{
    /// <summary>Reads the state that opened the turn before the file's open turn.</summary>
    /// <remarks>
    /// <para>Purpose: Names the units that the last resolution removed.</para>
    /// <para>When to use: Before the match database opens the file.</para>
    /// <para>Expected outcome: The open turn of the file and the state that opened the turn before, or null when the file has no such frame or does not read.</para>
    /// <para>Exceptions: None. A file that does not read is logged and skipped.</para>
    /// </remarks>
    /// <param name="path">The match file.</param>
    /// <param name="map">The match's map.</param>
    public static (int OpenTurn, MatchState Before)? ReadBefore(string path, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(map);
        try
        {
            using MatchRecordReader reader = MatchRecordReader.Open(path);
            int openTurn = reader.Steps.Where(step => step.Battle is null).Select(step => step.Turn).DefaultIfEmpty(0).Max();
            var previous = new StepKey(openTurn - 1, null, 0);
            return openTurn >= 2 && reader.Steps.Contains(previous) ? (openTurn, reader.FrameAt(previous, map)) : null;
        }
        catch (MatchStorageException exception)
        {
            GameLog.Debug("The births of the last turn could not be read from the file ({0})", exception.GetType().Name);
            return null;
        }
    }

    /// <summary>Seeds the ledger of a hosted match from the state that opened the turn before.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the turn summary of a loaded match show a casualty's flag and tooltip.</para>
    /// <para>When to use: By the code that makes a hosted match from an opened one.</para>
    /// <para>Expected outcome: The ledger is seeded when the opened match holds the earlier state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The hosted match, made from <paramref name="opened"/>.</param>
    /// <param name="opened">The opened match.</param>
    public static void Seed(HostedMatch match, OpenedMatch opened)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(opened);
        if (opened.TurnBefore is { } before)
        {
            match.Births.Note(before, opened.State);
        }
    }
}
