using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the rows and the total of the end-of-match standings.</summary>
/// <remarks>
/// <para>Purpose: The rows follow <c>buildStandings</c> in <c>standings.ts</c>, with the port's own additions for the built-in commander and a missing doctrine.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class StandingRowsTests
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
    public StandingRowsTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a commander's facts.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A commander with a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    /// <param name="cost">The cost.</param>
    /// <param name="count">The consultations.</param>
    /// <param name="seconds">The thinking time in seconds.</param>
    private static StandingCommander Led(int seat, double cost, int count, int seconds) =>
        new(new SeatId(seat), cost, count, TimeSpan.FromSeconds(seconds)) { ModelLabel = "Maker: Model Y [$3.00/M]", Effort = "high" };

    /// <summary>Four-place style standings show the order, the statuses, the commander lines and the total.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's four-place case for three seats, with a revealed Random draw.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows in place order and the summed cost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowsFollowThePlacesAndCarryTheCommanderLines()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.LastSideStanding, [3, 1, 2], [new(5, new SeatId(2), []), null, new(9, new SeatId(2), [])], [0, 4, 0]);
        view = view with { Seats = [.. view.Seats.Select(seat => seat.Id == new SeatId(1) ? seat with { RevealedDoctrine = new SeatDoctrine(DoctrineChoice.Random, Doctrine.Cautious) } : seat)] };

        MatchResultText text = MatchResults.Build(map, view, null, [Led(1, 1.92, 1, 90), Led(2, 0.5, 4, 3660), Led(3, 0, 0, 0)]);

        Assert.Equal(["Side2", "Side3", "Side1"], text.Rows.Select(row => row.Name));
        Assert.Equal(["Winner", "Out, turn 9", "Out, turn 5"], text.Rows.Select(row => row.Status));
        Assert.Equal(["1", "2", "3"], text.Rows.Select(row => row.PlaceText));
        StandingRow first = text.Rows.Single(row => row.Seat == new SeatId(1));
        Assert.Equal("Model Y \u00b7 High \u00b7 Random, drew Cautious 1 consultation 1:30 thinking $1.92", first.CommanderLine);
        Assert.Equal("4 consultations 1:01:00 thinking $0.50", text.Rows[0].CommanderLine![(text.Rows[0].Summary!.Length + 1)..]);
        Assert.Equal("$2.42", text.TotalCost);
    }

    /// <summary>A shared first place shows city hexes in place of Winner.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the shared first case.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both first seats show their city hexes, in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASharedFirstPlaceShowsCityHexes()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.TurnLimit, [1, 1, 3], [null, null, null], [4, 4, 1]);

        MatchResultText text = MatchResults.Build(map, view, new SeatId(2), []);

        Assert.Equal(["4 city hexes", "4 city hexes", "1 city hex"], text.Rows.Select(row => row.Status));
        Assert.Equal(["Side1", "Side2 (you)", "Side3"], text.Rows.Select(row => row.Name));
        Assert.All(text.Rows, row => Assert.Null(row.CommanderLine));
    }

    /// <summary>The knockout line names the side, the viewer, or an unknown side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the knocked-out-by cases.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: "you", the side's run with its seat, or "A side".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKnockoutLineNamesTheCreditedSide()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.LastSideStanding, [1, 3, 2], [null, new(5, new SeatId(1), []), new(9, new SeatId(6), [])], [4, 0, 0]);

        StandingRow byViewer = MatchResults.Build(map, view, new SeatId(1), []).Rows.Single(row => row.Seat == new SeatId(2));
        StandingRow bySide = MatchResults.Build(map, view, null, []).Rows.Single(row => row.Seat == new SeatId(2));
        StandingRow unknown = MatchResults.Build(map, view, null, []).Rows.Single(row => row.Seat == new SeatId(3));

        Assert.Equal("Knocked out by you", Assert.Single(byViewer.KnockedOutBy).Text);
        Assert.Equal(["Knocked out by ", "Side1"], bySide.KnockedOutBy.Select(run => run.Text));
        Assert.Equal(new SeatId(1), bySide.KnockedOutBy[1].Seat);
        Assert.Equal("Knocked out by A side", Assert.Single(unknown.KnockedOutBy).Text);
        Assert.DoesNotContain("(you)", MatchResults.Build(map, view, null, []).Rows[0].Name, StringComparison.Ordinal);
    }

    /// <summary>A seat with no place goes last and shows a dash.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the null place case.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unplaced seat is last with an en dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithNoPlaceGoesLast()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.TurnLimit, [1, 2, 3], [null, null, null], [3, 2, 1]);
        view = view with { Seats = [.. view.Seats.Select(seat => seat.Id == new SeatId(1) ? seat with { Place = null } : seat)] };

        MatchResultText text = MatchResults.Build(map, view, null, []);

        Assert.Equal(new SeatId(1), text.Rows[^1].Seat);
        Assert.Equal("\u2013", text.Rows[^1].PlaceText);
    }

    /// <summary>The built-in commander and the no-model seat read differently.</summary>
    /// <remarks>
    /// <para>Purpose: The port's own cases for a seat with no model.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: "Built-in commander" with its zero counts, and the reference's no-model words for a replay seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithNoModelReadsBuiltInOrNoModel()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.TurnLimit, [1, 2, 3], [null, null, null], [3, 2, 1]);

        MatchResultText text = MatchResults.Build(map, view, null, [new(new SeatId(1), 0, 0, TimeSpan.Zero) { BuiltIn = true }, new(new SeatId(2), 0, 0, TimeSpan.Zero)]);

        Assert.Equal("Built-in commander 0 consultations 0:00 thinking $0.00", text.Rows[0].CommanderLine);
        Assert.Equal("No model \u00b7 standing orders only 0 consultations 0:00 thinking $0.00", text.Rows[1].CommanderLine);
        Assert.Null(text.Rows[2].CommanderLine);
    }

    /// <summary>A model-led seat with no revealed doctrine shows no doctrine, and a human seat no commander line.</summary>
    /// <remarks>
    /// <para>Purpose: Never guess a doctrine, and never give a human a commander.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The summary has the model and effort only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingDoctrineIsLeftOutAndHumansHaveNoCommander()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.TurnLimit, [1, 2, 3], [null, null, null], [3, 2, 1]);
        view = view with { Seats = [.. view.Seats.Select(seat => seat.Id == new SeatId(2) ? seat with { Kind = SeatKind.Human } : seat)] };

        MatchResultText text = MatchResults.Build(map, view, new SeatId(2), [Led(1, 0, 2, 5), Led(2, 9, 9, 9)]);

        Assert.Equal("Model Y \u00b7 High 2 consultations 0:05 thinking $0.00", text.Rows[0].CommanderLine);
        Assert.Null(text.Rows[1].CommanderLine);
        Assert.Equal("$9.00", text.TotalCost);
    }

    /// <summary>The total skips a cost that is not finite, and a view with no result has no rows.</summary>
    /// <remarks>
    /// <para>Purpose: One bad value must not zero the total, and the standings exist only for a finished match.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sum of the finite costs, and no rows without a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTotalSkipsBadCostsAndARunningMatchHasNoRows()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.TurnLimit, [1, 2, 3], [null, null, null], [3, 2, 1]);

        Assert.Equal("$1.25", MatchResults.Build(map, view, null, [Led(1, double.NaN, 0, 0), Led(2, 1.25, 0, 0)]).TotalCost);

        MatchResultText running = MatchResults.Build(map, view with { Result = null }, null, [Led(1, 3, 0, 0)]);
        Assert.Empty(running.Rows);
        Assert.Equal("$0.00", running.TotalCost);
    }

    /// <summary>A recorded seat with no model reads the reference's no-model words.</summary>
    /// <remarks>
    /// <para>Purpose: The Electron game ran standing orders for such a seat, so its own words are true there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: "No model · standing orders only" with the zero counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordedSeatWithNoModelReadsNoModel()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.TurnLimit, [1, 2, 3], [null, null, null], [3, 2, 1]);
        var recorded = new AgentWars.Core.Recordings.RecordedCommander(new SeatId(1), null, null, 0, 0, TimeSpan.Zero);

        MatchResultText text = MatchResults.Build(map, view, null, [StandingCommander.From(recorded)]);

        Assert.Equal("No model \u00b7 standing orders only 0 consultations 0:00 thinking $0.00", text.Rows[0].CommanderLine);
    }
}
