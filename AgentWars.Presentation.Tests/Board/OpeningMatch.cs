using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Units;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Starts real matches for the board tests.</summary>
/// <remarks>
/// <para>Purpose: The board, orders and playback tests all need a true opening of a loaded map.</para>
/// <para>When to use: Call <see cref="Start"/> with a loaded map and the kinds of the seats.</para>
/// <para>Expected outcome: The opening state, and the view of one seat or of every side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OpeningMatch
{
    /// <summary>Starts a match with a fixed seed.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests the same opening every run.</para>
    /// <para>When to use: By the board tests.</para>
    /// <para>Expected outcome: The opening state of a small match with the seats given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="fog">Whether fog is on.</param>
    /// <param name="kinds">The kinds of the seats.</param>
    public static MatchState Start(GameMap map, bool fog, params SeatKind[] kinds)
    {
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), fog);
        return MatchSetup.Create(map, new NewMatchRequest(settings, [.. kinds.Select(kind => new SeatRequest(kind))], 12345), new SeededRandomSources());
    }

    /// <summary>Gives the view of one seat of a state.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the projection call.</para>
    /// <para>When to use: By the board tests.</para>
    /// <para>Expected outcome: The seat's view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat number from 1.</param>
    public static MatchView ViewOf(GameMap map, MatchState state, int seat) => MatchViewProjection.For(map, state, new SeatId(seat));
}
