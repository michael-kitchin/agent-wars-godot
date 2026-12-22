using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the results of a client that joined a match from another computer.</summary>
/// <remarks>
/// <para>Purpose: A joined client has no commander controls, only the cards that the host's status of every commander fills. Its results must show every commander, its thinking time and its cost, and the total, as a match in this process does.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MatchResultsJoinedTests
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
    public MatchResultsJoinedTests(MapFixture maps) => _maps = maps;

    /// <summary>The cards from the host's status give the rows their models, costs and the total.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1 is led by a model, seat 2 by the built-in commander and seat 3 is a model that cost nothing yet.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The rows carry the cost of each, a model that the client cannot name reads by its identifier, and the total adds the costs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCardsOfAJoinedClientFillEveryRow()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = FinishedViews.Of(map, GameEndReason.LastSideStanding, [1, 2, 3], [null, new SeatKnockout(5, new SeatId(1), []), new SeatKnockout(4, new SeatId(1), [])], [9, 0, 0]);
        CommanderCard[] cards =
        [
            new(new SeatId(1), "Side1", CommanderPhase.Ready) { Model = "maker/model-y", CostUsd = 0.42, Consultations = 3, ThinkTime = TimeSpan.FromSeconds(75) },
            new(new SeatId(2), "Side2", CommanderPhase.BuiltIn),
            new(new SeatId(3), "Side3", CommanderPhase.Out) { Model = "maker/model-z", CostUsd = 1.1, Consultations = 7, ThinkTime = TimeSpan.FromSeconds(200) },
        ];

        MatchResultText text = MatchResults.Build(map, view, new SeatId(1), StandingCommander.FromCards(cards, _ => null, _ => null));

        Assert.Equal("$1.52", text.TotalCost);
        StandingRow first = text.Rows.Single(row => row.Seat == new SeatId(1));
        StandingRow built = text.Rows.Single(row => row.Seat == new SeatId(2));
        StandingRow out3 = text.Rows.Single(row => row.Seat == new SeatId(3));
        Assert.Equal("$0.42", first.Cost);
        Assert.Contains("maker/model-y", first.Summary, StringComparison.Ordinal);
        Assert.Equal(CommanderTexts.BuiltInSummary, built.Summary);
        Assert.Equal("$0.00", built.Cost);
        Assert.Equal("$1.10", out3.Cost);
        Assert.Contains("maker/model-z", out3.Summary, StringComparison.Ordinal);
    }
}
