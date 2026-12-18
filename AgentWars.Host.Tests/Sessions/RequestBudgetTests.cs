using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks the cap on what one client has sent and the session has not handled.</summary>
/// <remarks>
/// <para>Purpose: A burst of large lines must not fill the memory while the session is busy, and a client must go on when the session catches up.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RequestBudgetTests
{
    /// <summary>After 32 requests the reader waits, and one handled request lets it go on.</summary>
    [Fact]
    public async Task The33rdRequestWaitsForTheSessionToHandleOne()
    {
        var budget = new RequestBudget();
        for (int index = 0; index < RequestBudget.MaxRequests; index++)
        {
            await budget.WaitForRoomAsync(TestContext.Current.CancellationToken);
            budget.Add(10);
        }

        Task waiting = budget.WaitForRoomAsync(TestContext.Current.CancellationToken);
        Assert.False(waiting.IsCompleted);

        budget.Release(10);

        await waiting.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
        Assert.Equal(RequestBudget.MaxRequests - 1, budget.Requests);
    }

    /// <summary>The bytes that were read and not handled never pass 2 MiB, whatever size the next line has.</summary>
    [Fact]
    public async Task TheBytesNeverPassTwoMebibytes()
    {
        var budget = new RequestBudget();
        const int Line = SocketLimits.MaxLineBytes;
        long peak = 0;

        // A reader that reads lines of the longest size while a "session" releases them one by one.
        for (int index = 0; index < 6; index++)
        {
            Task room = budget.WaitForRoomAsync(TestContext.Current.CancellationToken);
            if (!room.IsCompleted)
            {
                budget.Release(Line);
                await room.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
            }

            budget.Add(Line);
            peak = Math.Max(peak, budget.Bytes);
        }

        Assert.True(peak <= RequestBudget.MaxBytes, $"{peak} bytes");
        Assert.True(peak >= Line);
    }

    /// <summary>A wait that is cancelled ends with the cancellation.</summary>
    [Fact]
    public async Task ACancelledWaitEnds()
    {
        var budget = new RequestBudget();
        for (int index = 0; index < RequestBudget.MaxRequests; index++)
        {
            budget.Add(1);
        }

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        Task waiting = budget.WaitForRoomAsync(cancellation.Token);

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
    }
}
