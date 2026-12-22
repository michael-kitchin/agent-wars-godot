using AgentWars.Host.Clients;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Checks the count that makes a client stop reading when its screen is far behind.</summary>
/// <remarks>
/// <para>Purpose: The client keeps at most 1,024 updates or 64 MiB, and a map load must not come near either.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UpdateBacklogTests
{
    /// <summary>The count of updates fills at 1,024 and empties again.</summary>
    [Fact]
    public void TheCountOfUpdatesFillsAndEmpties()
    {
        var backlog = new UpdateBacklog();
        for (int count = 0; count < UpdateBacklog.MaxUpdates - 1; count++)
        {
            backlog.Added(10);
        }

        Assert.False(backlog.IsFull);
        backlog.Added(10);
        Assert.True(backlog.IsFull);
        backlog.Removed(10);
        Assert.False(backlog.IsFull);
    }

    /// <summary>The bytes fill at 64 MiB, even with few updates.</summary>
    [Fact]
    public void TheBytesFillAtSixtyFourMebibytes()
    {
        var backlog = new UpdateBacklog();

        backlog.Added(32 * 1024 * 1024);
        Assert.False(backlog.IsFull);
        backlog.Added(32 * 1024 * 1024);

        Assert.True(backlog.IsFull);
    }

    /// <summary>A map load takes a handful of updates and a few megabytes, far under the limits.</summary>
    [Fact]
    public void AMapLoadIsFarUnderTheLimits()
    {
        var backlog = new UpdateBacklog();

        for (int count = 0; count < 40; count++)
        {
            backlog.Added(1024 * 1024);
        }

        Assert.False(backlog.IsFull);
        Assert.True(40 * 1024 * 1024 < UpdateBacklog.MaxBytes);
    }

    /// <summary>The wait ends when the screen takes an update, and counts never go below zero.</summary>
    [Fact]
    public async Task TheWaitEndsWhenTheScreenTakesAnUpdate()
    {
        var backlog = new UpdateBacklog();
        for (int count = 0; count < UpdateBacklog.MaxUpdates; count++)
        {
            backlog.Added(1);
        }

        Task waiting = backlog.WaitForRoomAsync(TestContext.Current.CancellationToken);
        Assert.False(waiting.IsCompleted);
        backlog.Removed(1);
        await waiting;

        for (int count = 0; count < UpdateBacklog.MaxUpdates + 5; count++)
        {
            backlog.Removed(1);
        }

        Assert.False(backlog.IsFull);
        await backlog.WaitForRoomAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Closing the client ends the wait.</summary>
    [Fact]
    public async Task ClosingTheClientEndsTheWait()
    {
        var backlog = new UpdateBacklog();
        for (int count = 0; count < UpdateBacklog.MaxUpdates; count++)
        {
            backlog.Added(1);
        }

        using var cancellation = new CancellationTokenSource();
        Task waiting = backlog.WaitForRoomAsync(cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        await Waiting.UntilAsync(() => waiting.IsCompleted);
    }
}
