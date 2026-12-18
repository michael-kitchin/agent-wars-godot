using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;

namespace AgentWars.Host.Saving;

/// <summary>What a load asks for.</summary>
/// <remarks>
/// <para>Purpose: Groups the choices of a load, so the console and the client use one entry.</para>
/// <para>When to use: Given to <see cref="SavedMatch.OpenAsync"/>.</para>
/// <para>Expected outcome: An immutable value. Neither the path nor the folder is ever written to a log or an exception.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Path">The match file that the player chose.</param>
/// <param name="MatchesFolder">The folder that holds the matches this program writes.</param>
/// <param name="AiSeats">The human seats that go to an AI commander.</param>
/// <param name="HumanSeats">The AI seats that a person played before and that go back to a person.</param>
/// <param name="LoadMap">Loads a map by its ID, or throws when it cannot.</param>
public sealed record MatchLoadRequest(string Path, string MatchesFolder, ImmutableArray<SeatId> AiSeats, ImmutableArray<SeatId> HumanSeats, Func<string, GameMap> LoadMap)
{
    /// <summary>The folder for automatic saves, or null for none, which the console leaves.</summary>
    public AutosaveFolder? Autosaves { get; init; }
}
