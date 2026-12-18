using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests that a quit waits for the matches that are closing.</summary>
/// <remarks>
/// <para>Purpose: A quit that does not wait loses the last turns of the match file.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PendingClosingsTests
{
    /// <summary>With no match closing, the program ends at once.</summary>
    [Fact]
    public void NothingToCloseQuitsAtOnce() => Assert.True(new PendingClosings().MayQuit(TimeSpan.Zero));

    /// <summary>A quit waits from the call on until the last of two matches is closed.</summary>
    [Fact]
    public async Task AQuitWaitsForEveryMatch()
    {
        var closings = new PendingClosings();
        var first = new TaskCompletionSource();
        var second = new TaskCompletionSource();

        closings.Run(() => first.Task);
        closings.Run(() => second.Task);
        Assert.Equal(2, closings.Count);
        Assert.False(closings.MayQuit(TimeSpan.Zero));

        first.SetResult();
        await CountAsync(closings, 1);
        Assert.False(closings.MayQuit(TimeSpan.Zero));

        second.SetResult();
        await CountAsync(closings, 0);
        Assert.True(closings.MayQuit(TimeSpan.Zero));
    }

    /// <summary>A close that hangs holds up a quit only until the limit.</summary>
    [Fact]
    public void ACloseThatHangsIsCutOffAtTheLimit()
    {
        var closings = new PendingClosings();
        closings.Run(() => new TaskCompletionSource().Task);

        Assert.False(closings.MayQuit(PendingClosings.Limit - TimeSpan.FromMilliseconds(1)));
        Assert.True(closings.MayQuit(PendingClosings.Limit));
    }

    /// <summary>A close that fails, at once or later, no longer holds up a quit.</summary>
    [Fact]
    public async Task ACloseThatFailsIsNotWaitedFor()
    {
        var closings = new PendingClosings();

        closings.Run(() => throw new InvalidOperationException("at once"));
        closings.Run(() => Task.FromException(new InvalidOperationException("later")));

        await CountAsync(closings, 0);
    }

    /// <summary>Waits until a number of matches are still closing.</summary>
    /// <param name="closings">The closings.</param>
    /// <param name="count">The number.</param>
    private static async Task CountAsync(PendingClosings closings, int count)
    {
        while (closings.Count != count)
        {
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
