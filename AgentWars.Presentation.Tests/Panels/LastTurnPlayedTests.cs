using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests that a finished match names the last turn that it played.</summary>
/// <remarks>
/// <para>Purpose: The resolution that ends a match moves the turn number on, so the number of a finished match names a turn that was never played. A match that a person ended is not resolved.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each row of the rule holds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class LastTurnPlayedTests(MapFixture maps)
{
    private MatchView At(int turn, GameEndReason? reason)
    {
        MatchView finished = FinishedViews.Of(maps.Map("western_europe"), reason ?? GameEndReason.TurnLimit, [1, 2, 3], [null, null, null], [3, 2, 1]);
        return finished with { TurnNumber = turn, Result = reason is null ? null : finished.Result };
    }

    /// <summary>A running match names its current turn.</summary>
    /// <remarks>
    /// <para>Purpose: Without a result nothing has moved the number on.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The turn number itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARunningMatchNamesItsCurrentTurn() => Assert.Equal(7, LastTurnPlayed.Of(At(7, null)));

    /// <summary>A match that a person ended names its own turn.</summary>
    /// <remarks>
    /// <para>Purpose: The turn was not resolved, so the number was not moved on.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The turn number itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMatchThatAPersonEndedNamesItsOwnTurn() => Assert.Equal(12, LastTurnPlayed.Of(At(12, GameEndReason.EndedByHuman)));

    /// <summary>Any other result names the turn before the number, and at least turn 1.</summary>
    /// <remarks>
    /// <para>Purpose: The last resolution moved the number on, also in a match that ended on turn 1.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One less than the number, never below 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(GameEndReason.TurnLimit, 12, 11)]
    [InlineData(GameEndReason.MutualElimination, 5, 4)]
    [InlineData(GameEndReason.TurnLimit, 2, 1)]
    [InlineData(GameEndReason.TurnLimit, 1, 1)]
    public void AnyOtherResultNamesTheTurnBefore(GameEndReason reason, int number, int expected) => Assert.Equal(expected, LastTurnPlayed.Of(At(number, reason)));

    /// <summary>A match played to its two-turn limit by the real turn lifecycle names turn 2 in its result and top bar.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the result from the real view of a match that Core played, so the rule is checked against the number that the lifecycle really stores, and not against a number that a test chose.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The state's number is 3 after the last resolution and after a round trip through a match file, as an earlier build stored it, and the result's date line, its turn limit sentence and the top bar's turn all say 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMatchPlayedToItsTurnLimitNamesTheLastTurnItPlayedAlsoReadBackFromAFile()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai);
        state = state with { Settings = state.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 2) } };
        for (int turn = 0; turn < 2; turn++)
        {
            state = TurnLifecycle.FinishTurn(TurnLifecycle.BeginResolution(state), map);
        }

        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(state);
        await database.DisposeAsync();
        state = MatchStateReader.Read(database.FilePath, map);

        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        MatchResultText result = MatchResults.Build(map, view, null, []);
        TopBarModel bar = TopBarModel.Create(map, view, [], null, null);

        Assert.Equal(3, view.TurnNumber);
        Assert.StartsWith("Turn 2 · ", result.DateLine, StringComparison.Ordinal);
        Assert.Equal("Turn 2 · Observing", bar.Turn);
        Assert.DoesNotContain("turn 3", string.Concat(result.Line.Select(run => run.Text)), StringComparison.Ordinal);
    }
}
