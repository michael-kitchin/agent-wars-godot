using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Loads a match from its saved moments and plays it on to the same end.</summary>
/// <remarks>
/// <para>Purpose: Proves that from the open turn of any saved state, the same players and the same random numbers give exactly the same final state, with only the differences of <see cref="ResumeDifferences.Allowed"/>.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Every loaded run ends equal to the uninterrupted one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ResumedMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Three scripted sides are loaded at the opening of every turn.</summary>
    /// <remarks>
    /// <para>Purpose: The simplest load, between turns, with no human edits.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Six points, one for each turn, and no difference at any of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AScriptedMatchResumesFromEveryTurn()
    {
        using ResumedRun run = await ResumedRun.RecordAsync(new RunScript(maps.Map, "AAA", 6), TestContext.Current.CancellationToken);
        IReadOnlyList<int> points = run.TurnOpenings();

        Assert.Equal(6, points.Count);
        foreach (int point in points)
        {
            ResumeOutcome outcome = await run.ResumeAsync(point, TestContext.Current.CancellationToken);
            Assert.True(outcome.Differences.Count == 0, $"Loaded after write {point} on turn {outcome.OpenTurn}: {string.Join("; ", outcome.Differences)}");
            Assert.NotEqual(0, outcome.Compared);
        }
    }

    /// <summary>A human, an AI and a human are loaded after every write of the match, mid-planning included.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the edits of a planning, which the file keeps, are not given twice or lost: the players give a build queue edit, a hire and a standing order, and only the ones that the loaded state does not show yet.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Points of every kind, including writes between the edits of one turn, and no difference at any of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHumanMatchResumesFromEveryStoredState()
    {
        var script = new RunScript(maps.Map, "HAH", 4) { Prepare = state => state.WithSeat(new SeatId(1), seat => seat with { Credits = 10_000 }).WithSeat(new SeatId(3), seat => seat with { Credits = 10_000 }) };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);
        IReadOnlyList<int> points = run.StoredStates();

        Assert.True(points.Count > run.TurnOpenings().Count, "The match stored nothing between its turn openings.");
        Assert.Contains(points, point => run.Operations[point].Step is null);
        foreach (int point in points)
        {
            ResumeOutcome outcome = await run.ResumeAsync(point, TestContext.Current.CancellationToken);
            Assert.True(outcome.Differences.Count == 0, $"Loaded after write {point} on turn {outcome.OpenTurn}: {string.Join("; ", outcome.Differences)}");
            Assert.NotEqual(0, outcome.Compared);
        }
    }

    /// <summary>A changed credit, standing order or statistic is reported, and the allowed statistic is not.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison must be able to fail. One value of a copy of the final state is changed for each kind, and each change must be named. The one member that a load may change is changed too, and must not be named.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each of the three changes is reported with its own path, and the lost units of the first record after the load are not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AChangedStateIsReported()
    {
        using ResumedRun run = await ResumedRun.RecordAsync(new RunScript(maps.Map, "HA", 3), TestContext.Current.CancellationToken);
        MatchState final = run.Final;
        const int openTurn = 2;
        MatchState withOrder = run.Operations.Select(operation => operation.State).First(state => !state.StandingOrders.IsEmpty);

        Assert.Null(ResumeDifferences.Compare(final, final, openTurn));
        Assert.Contains("Credits", ResumeDifferences.Compare(final, final.WithSeat(new SeatId(1), seat => seat with { Credits = seat.Credits + 1 }), openTurn));
        Assert.Contains("StandingOrders", ResumeDifferences.Compare(final, final with { StandingOrders = final.StandingOrders.IsEmpty ? withOrder.StandingOrders : final.StandingOrders.Clear() }, openTurn));
        MatchState earlier = final with { Statistics = final.Statistics with { Sides = [.. final.Statistics.Sides.Select(side => side.TurnNumber == 2 ? side with { Hexes = side.Hexes + 1 } : side)] } };
        Assert.Contains("Statistics", ResumeDifferences.Compare(final, earlier, openTurn));
        MatchState allowed = final with { Statistics = final.Statistics with { Sides = [.. final.Statistics.Sides.Select(side => side.TurnNumber == openTurn + 1 ? side with { UnitsLost = 99 } : side)] } };
        Assert.Null(ResumeDifferences.Compare(final, allowed, openTurn));

        SortedDictionary<string, List<string>> tables = ResumedFiles.Tables(run.FinalFile!);
        SortedDictionary<string, List<string>> changed = new(tables.ToDictionary(pair => pair.Key, pair => pair.Key == "res_s_treasury" ? [.. pair.Value.Skip(1), pair.Value[0] + "changed"] : pair.Value));
        Assert.Empty(ResumeDifferences.CompareTables(tables, tables, openTurn));
        Assert.StartsWith("Table res_s_treasury differs", Assert.Single(ResumeDifferences.CompareTables(tables, changed, openTurn)), StringComparison.Ordinal);
    }
}
