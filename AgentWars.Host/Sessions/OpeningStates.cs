using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Sessions;

/// <summary>Makes the opening state of a hosted match.</summary>
/// <remarks>
/// <para>Purpose: Keeps the builders of the opening state out of <see cref="HostedMatch"/>, which holds the match while it is played.</para>
/// <para>When to use: By the constructors of <see cref="HostedMatch"/>.</para>
/// <para>Expected outcome: A match on turn 1 in the planning phase, with the random numbers drawn in the reference's order.</para>
/// <para>Exceptions: Whatever <see cref="MatchSetup.Create"/> raises for a request it refuses.</para>
/// </remarks>
internal static class OpeningStates
{
    /// <summary>Puts the options for messages and agreements into an opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Every match used the default options until the console could name others.</para>
    /// <para>When to use: By the constructor of the hosted match.</para>
    /// <para>Expected outcome: The same state when no options are given, and otherwise the state with them in its settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="diplomacy">The options, or null for the defaults.</param>
    internal static MatchState WithDiplomacy(MatchState state, DiplomacySettings? diplomacy) =>
        diplomacy is null ? state : state with { Settings = state.Settings with { Diplomacy = diplomacy } };

    /// <summary>Makes the opening state of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat a home in the map's order and its opening units.</para>
    /// <para>When to use: By the constructor of the hosted match.</para>
    /// <para>Expected outcome: A match on turn 1 in the planning phase.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seats">The seats, whose kinds and nicknames the match takes.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="doctrines">The doctrine choice of each seat in seat order, or empty for balanced seats.</param>
    /// <exception cref="ArgumentException">The map does not take that many seats.</exception>
    internal static MatchState OpeningState(GameMap map, SeatList seats, uint seed, IRandomSources random, ImmutableArray<DoctrineChoice> doctrines)
    {
        ArgumentNullException.ThrowIfNull(seats);
        return OpeningState(map, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind, Doctrine: doctrines.IsDefaultOrEmpty ? DoctrineChoice.Balanced : doctrines[seat.Id.Number - 1], Nickname: seat.Nickname))], seed, random);
    }

    /// <summary>Makes the opening state of a match from what each seat asks for.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that builds the request for the fixed settings.</para>
    /// <para>When to use: By the constructors.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: Whatever <see cref="MatchSetup.Create"/> raises for a request it refuses.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="requests">What each seat asks for.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources of the match.</param>
    internal static MatchState OpeningState(GameMap map, ImmutableArray<SeatRequest> requests, uint seed, IRandomSources random) =>
        OpeningState(map, new MatchOpening(requests, MatchOpening.DefaultSettings, seed), random);

    /// <summary>Makes the opening state of a match from an opening.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that builds the request, whatever the settings.</para>
    /// <para>When to use: By the constructors and by <see cref="HostedMatch.Create"/>.</para>
    /// <para>Expected outcome: The opening state, with the random numbers drawn in the reference's order.</para>
    /// <para>Exceptions: Whatever <see cref="MatchSetup.Create"/> raises for a request it refuses.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="opening">The seats, settings and seed.</param>
    /// <param name="random">The random sources of the match.</param>
    internal static MatchState OpeningState(GameMap map, MatchOpening opening, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Opening a match on {0} with {1} seats", map.Profile.Id, opening.Seats.Length);
        return MatchSetup.Create(map, new NewMatchRequest(opening.Settings, opening.Seats, opening.Seed), random);
    }
}
