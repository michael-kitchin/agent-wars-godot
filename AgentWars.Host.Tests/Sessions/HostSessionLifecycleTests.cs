using AgentWars.Core.State;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests how a session copes with a stuck commander and with cancellation.</summary>
/// <remarks>
/// <para>Purpose: Proves a commander that never answers cannot stop a match, and that cancelling ends the run and tells the clients.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionLifecycleTests
{
    /// <summary>Two AI seats whose commander never finishes.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the deadline settles every consultation, so the match still ends.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: The match ends on turn 4 after three turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CommanderThatNeverFinishesDoesNotStopTheMatch()
    {
        await using var harness = new SessionTestHarness("AA", turnLimit: 3, commander: new NeverFinishingCommander());

        GameState final = await harness.Running;

        Assert.Equal(4, final.TurnNumber);
    }

    /// <summary>Cancelling the run ends it and tells the clients.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a shutdown reaches every connected client as a close.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: RunAsync throws OperationCanceledException and the client's connection ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingTheRunEndsItAndClosesClients()
    {
        await using var harness = new SessionTestHarness("HH");
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await harness.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => harness.Running);
        await client.Closed.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }
}
