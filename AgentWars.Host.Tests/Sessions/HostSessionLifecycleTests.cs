using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests how a session copes with a stuck commander and with cancellation.</summary>
/// <remarks>
/// <para>Purpose: Proves a commander that never answers cannot stop a match, and that cancelling ends the run and tells the clients.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionLifecycleTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Two AI seats whose commander never finishes.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the deadline settles every consultation, so the match still ends.</para>
    /// <para>When to use: Run it after a change to consultations or how a session ends.</para>
    /// <para>Expected outcome: The match ends on turn 4 after three turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CommanderThatNeverFinishesDoesNotStopTheMatch()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, commander: new NeverFinishingCommander(), commanderDeadline: TimeSpan.FromMilliseconds(100));

        MatchState final = await harness.Running;

        Assert.Equal(4, final.TurnNumber);
    }

    /// <summary>A session stores the opening state first and then each resolved turn, the last one open for planning.</summary>
    /// <remarks>
    /// <para>Purpose: Proves what reaches the match file.</para>
    /// <para>When to use: Run it after a change to how a session stores or ends.</para>
    /// <para>Expected outcome: Four states for three turns, on turns 1 to 4, all in planning, because the run limit ends the run and not the match. The run returns an ended match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SessionStoresTheOpeningAndEachResolvedTurn()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3);

        MatchState final = await harness.Running;

        IReadOnlyList<MatchState> stored = harness.Store.States;
        Assert.Equal([1, 2, 3, 4], stored.Select(state => state.TurnNumber));
        Assert.Equal(MatchPhase.Planning, stored[0].Phase);
        Assert.All(stored, state => Assert.Equal(MatchPhase.Planning, state.Phase));
        Assert.Equal(MatchPhase.Ended, final.Phase);
        Assert.Equal(final.TurnNumber, stored[^1].TurnNumber);
    }

    /// <summary>Cancelling the run ends it and tells the clients.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a shutdown reaches every connected client as a close.</para>
    /// <para>When to use: Run it after a change to consultations or how a session ends.</para>
    /// <para>Expected outcome: RunAsync throws OperationCanceledException and the client's connection ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingTheRunEndsItAndClosesClients()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await harness.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => harness.Running);
        await client.Closed.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    /// <summary>Two AI seats whose commander gives illegal orders.</summary>
    /// <remarks>
    /// <para>Purpose: Proves illegal orders from a commander count as no orders.</para>
    /// <para>When to use: Run it after a change to consultations or how a session ends.</para>
    /// <para>Expected outcome: The match ends after three turns, and no unit has moved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task IllegalCommanderOrdersCountAsNone()
    {
        var commander = new IllegalCommander();
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, commander: commander);

        MatchState final = await harness.Running;

        Assert.Equal(4, final.TurnNumber);
        Assert.Equal(2, commander.Start.Count);
        Assert.All(commander.Start.Values.SelectMany(units => units), start => Assert.Equal(start.Cell, final.Units.Single(unit => unit.Id == start.Id).Cell));
    }

    /// <summary>A match of three human seats and no AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a match with no AI seat never asks a commander for anything, which also means that it needs no key.</para>
    /// <para>When to use: Run it after a change to consultations or how a session starts.</para>
    /// <para>Expected outcome: The match ends on turn 4 after three turns, and the commander has not been called. The count is read at the end because the commander pool catches an exception from a commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AllHumanMatchNeverConsultsACommander()
    {
        var commander = new CountingCommander();
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, commander: commander);
        Task<MatchView>[] players = [.. Enumerable.Range(1, 3).Select(harness.PlayAsync)];

        MatchState final = await harness.Running;
        await Task.WhenAll(players);

        Assert.Equal(4, final.TurnNumber);
        Assert.Equal(0, commander.Calls);
    }
}
