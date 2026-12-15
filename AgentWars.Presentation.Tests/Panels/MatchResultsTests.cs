using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the heading, the date line and the result line of a finished match.</summary>
/// <remarks>
/// <para>Purpose: The sentences follow <c>standings.ts</c>, with the names that the top bar uses.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MatchResultsTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public MatchResultsTests(MapFixture maps) => _maps = maps;

    /// <summary>Builds a finished match of three AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The places, knockouts and counts are set by the caller.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A view with a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="reason">Why the match ended.</param>
    /// <param name="places">The place of each seat, in seat order.</param>
    /// <param name="knockouts">The knockout of each seat, in seat order, with null for a seat still in.</param>
    /// <param name="counts">The city hexes of each seat.</param>
    private static MatchView Finished(GameMap map, GameEndReason reason, int[] places, SeatKnockout?[] knockouts, int[] counts)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai), 1);
        ImmutableArray<SeatSummary> seats = [.. view.Seats.Select((seat, at) => seat with { Place = places[at], Knockout = knockouts[at], Nickname = "Side" + (at + 1) })];
        SeatId? winner = places.Count(place => place == 1) == 1 ? seats[Array.IndexOf(places, 1)].Id : null;
        return view with
        {
            Seats = seats,
            TurnNumber = 12,
            Result = new MatchResult(reason, winner),
            CityCounts = [.. seats.Select((seat, at) => new SeatCityCount(seat.Id, counts[at]))],
        };
    }

    /// <summary>Joins the runs into a sentence.</summary>
    /// <remarks>
    /// <para>Purpose: The tests compare the words.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The result text.</param>
    private static string Words(MatchResultText text) => string.Concat(text.Line.Select(run => run.Text));

    /// <summary>The last side standing names the side it knocked out last.</summary>
    /// <remarks>
    /// <para>Purpose: The victim is chosen by the latest turn, then by seat order, and the winner and victim carry their seats.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The reference's two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LastSideStandingNamesTheLatestVictim()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = Finished(map, GameEndReason.LastSideStanding, [1, 3, 2], [null, new(5, new SeatId(1), []), new(9, new SeatId(1), [])], [4, 0, 0]);

        MatchResultText text = MatchResults.Build(map, view, null);

        Assert.Equal("Side1 is the last side standing. It knocked out Side3 on turn 9.", Words(text));
        Assert.Equal(new SeatId(1), text.Line[0].Seat);
        Assert.Equal(new SeatId(3), text.Line[2].Seat);
        Assert.Equal("Side1 wins.", text.Heading);
    }

    /// <summary>A last side standing with no victim leaves out the second sentence, and a tie in turns goes to the lower seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two edge cases of the line.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One sentence, then the lower seat's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoVictimAndTiedTurns()
    {
        GameMap map = _maps.Map("western_europe");

        Assert.Equal("Side1 is the last side standing.", Words(MatchResults.Build(map, Finished(map, GameEndReason.LastSideStanding, [1, 2, 3], [null, new(3, null, []), new(4, null, [])], [1, 0, 0]), null)));
        Assert.EndsWith("It knocked out Side2 on turn 6.", Words(MatchResults.Build(map, Finished(map, GameEndReason.LastSideStanding, [1, 2, 3], [null, new(6, new SeatId(1), []), new(6, new SeatId(1), [])], [1, 0, 0]), null)), StringComparison.Ordinal);
    }

    /// <summary>A turn limit and a mutual wipe name one winner or share first place.</summary>
    /// <remarks>
    /// <para>Purpose: Two and three sides share first place, and a single winner holds the most city hexes.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The reference's sentences, with "1 city hex" for one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SharedFirstPlaceAndSingleWinners()
    {
        GameMap map = _maps.Map("western_europe");

        Assert.Equal("Side2 holds the most city hexes at the end of turn 12.", Words(MatchResults.Build(map, Finished(map, GameEndReason.TurnLimit, [2, 1, 3], [null, null, null], [3, 5, 1]), null)));
        Assert.Equal("Side1 holds the most city hexes.", Words(MatchResults.Build(map, Finished(map, GameEndReason.MutualElimination, [1, 2, 3], [null, null, null], [3, 2, 1]), null)));
        Assert.Equal("Side1 and Side2 share first place with 4 city hexes each.", Words(MatchResults.Build(map, Finished(map, GameEndReason.TurnLimit, [1, 1, 3], [null, null, null], [4, 4, 1]), null)));
        Assert.Equal("Side1, Side2, and Side3 share first place with 1 city hex each.", Words(MatchResults.Build(map, Finished(map, GameEndReason.MutualElimination, [1, 1, 1], [null, null, null], [1, 1, 1]), null)));
    }

    /// <summary>A match the human ended says so, and an unranked first place gives no line.</summary>
    /// <remarks>
    /// <para>Purpose: The human's end comes before the first-place check, and a last side standing needs a single first place.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The ending sentence, and an empty line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HumanEndedAndNoFirstPlace()
    {
        GameMap map = _maps.Map("western_europe");

        Assert.Equal("You ended the match on turn 12.", Words(MatchResults.Build(map, Finished(map, GameEndReason.EndedByHuman, [1, 1, 3], [null, null, null], [2, 2, 0]), null)));
        Assert.Empty(MatchResults.Build(map, Finished(map, GameEndReason.LastSideStanding, [1, 1, 3], [null, null, null], [2, 2, 0]), null).Line);
    }

    /// <summary>A watched match names the winner, a played one gives the place, and the date line carries the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The heading comes from the dialog's text, and the date line adds the date.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A heading, and "Turn 12 · month, Year n".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HeadingAndDateLine()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = Finished(map, GameEndReason.TurnLimit, [2, 1, 3], [null, null, null], [3, 5, 1]);

        Assert.Equal("You placed 2nd of 3.", MatchResults.Build(map, view, new SeatId(1)).Heading);
        string date = MatchResults.Build(map, view, null).DateLine;
        Assert.StartsWith("Turn 12 · ", date, StringComparison.Ordinal);
        Assert.Contains("Year", date, StringComparison.Ordinal);
    }
}
