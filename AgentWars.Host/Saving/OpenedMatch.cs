using System.Collections.Immutable;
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
}
