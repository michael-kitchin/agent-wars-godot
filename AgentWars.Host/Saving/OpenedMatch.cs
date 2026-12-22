using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;

namespace AgentWars.Host.Saving;

/// <summary>A match file that was opened, with its map and its prepared state.</summary>
/// <remarks>
/// <para>Purpose: Hands everything a session needs to go on to the code that starts it.</para>
/// <para>When to use: Returned by <see cref="SavedMatch.OpenAsync"/>. The receiver owns the database and disposes it.</para>
/// <para>Expected outcome: The database holds the exclusive lock of the file, and the state is what <c>LoadedStates.Prepare</c> made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The map the header names.</param>
/// <param name="Database">The open database that goes on writing the match.</param>
/// <param name="State">The state, with the seats handed over.</param>
/// <param name="Header">The header as the file had it before any hand over.</param>
public sealed record OpenedMatch(GameMap Map, MatchDatabase Database, MatchState State, MatchFileHeader Header)
{
    /// <summary>The seats that changed hands for this load.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the file say in <c>match_loaded</c> which seats were handed over by the load itself.</para>
    /// <para>When to use: Read when the session is made.</para>
    /// <para>Expected outcome: The seats of both lists, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SeatId> Handed { get; init; } = [];

    /// <summary>The state that opened the turn before the open turn, or null when the file holds none.</summary>
    /// <remarks>
    /// <para>Purpose: The units that the last resolution removed are the ones that this state has and <see cref="State"/> does not. Their births go to the first view.</para>
    /// <para>When to use: Read by <see cref="LoadedBirths.Seed"/>.</para>
    /// <para>Expected outcome: Set by the opening of a file that holds the earlier frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState? TurnBefore { get; init; }

    /// <summary>Whether the open file is a copy that this load made.</summary>
    /// <remarks>
    /// <para>Purpose: A load that is refused after the file was opened must leave nothing behind, and must never delete the player's own file.</para>
    /// <para>When to use: By <see cref="DiscardAsync"/>.</para>
    /// <para>Expected outcome: False for a file that lies in the matches folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsCopy { get; init; }

    /// <summary>Closes the file of a load that is given up, and deletes it when this load made it.</summary>
    /// <remarks>
    /// <para>Purpose: Serves every refusal between the opening of the file and the start of the session, such as a wrong model list.</para>
    /// <para>When to use: Only before a session has the database.</para>
    /// <para>Expected outcome: The database is closed. The matches folder holds what it held before the load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task DiscardAsync()
    {
        GameLog.Debug("Giving up a load of a saved match");
        await Database.DisposeAsync().ConfigureAwait(false);
        if (IsCopy)
        {
            SavedMatch.DeleteQuietly(Database.FilePath);
        }
    }
}
