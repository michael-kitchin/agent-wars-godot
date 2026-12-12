using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Scenarios;

/// <summary>Tests a match of six sides, three of them human.</summary>
/// <remarks>
/// <para>Purpose: Starts six seats with default homes on a regional map and on the global map. The reference has no answer for these.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Units for every seat, one seat on each hex, and the right codes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SixSidedMatchTests
{
    /// <summary>Starts six seats on a map and checks the result.</summary>
    /// <remarks>
    /// <para>Purpose: Seats go human, AI, human, AI, human, AI with homes by default.</para>
    /// <para>When to use: By the two tests below.</para>
    /// <para>Expected outcome: Nothing, or a failed assertion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The ID of the map to load.</param>
    private static void StartsSixSeats(string mapId)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
        SeatKind[] kinds = [SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai];
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), [.. kinds.Select(kind => new SeatRequest(kind))], 12345);

        MatchState state = MatchSetup.Create(map, request, new SeededRandomSources());

        Assert.Equal(["h1", "a1", "h2", "a2", "h3", "a3"], state.Seats.Select(seat => seat.Code.ToString()));
        Assert.All(state.Seats, seat => Assert.Contains(state.Units, unit => unit.Owner.Seat == seat.Id && unit.Id.Side == seat.Code));
        Assert.All(state.Units.GroupBy(unit => unit.Cell), group => Assert.Single(group.Select(unit => unit.Owner.Seat).Distinct()));
        Assert.Equal(6, state.Seats.Select(seat => seat.Home.Id).Distinct().Count());
    }

    /// <summary>Six seats start on Northern America.</summary>
    /// <remarks>
    /// <para>Purpose: The regional map has six side groups.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A valid start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsStartOnNorthernAmerica() => StartsSixSeats("northern_america");

    /// <summary>Six seats start on the global map.</summary>
    /// <remarks>
    /// <para>Purpose: The global map takes six sides.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A valid start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsStartOnTheGlobalMap() => StartsSixSeats("global");
}
