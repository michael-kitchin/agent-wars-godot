using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the line that keeps the battle's requests in order.</summary>
/// <remarks>
/// <para>Purpose: A cargo edit must reach the host before the Ready that follows it, even when the edit is slow.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RequestLineTests
{
    /// <summary>A slow request finishes before a quick one that was queued after it starts.</summary>
    [Fact]
    public async Task RequestsRunOneAfterTheOtherInTheOrderQueued()
    {
        var line = new RequestLine();
        List<string> events = [];
        var release = new TaskCompletionSource();

        Task first = line.EnqueueAsync(async () =>
        {
            events.Add("first starts");
            await release.Task;
            events.Add("first ends");
        });
        Task second = line.EnqueueAsync(() =>
        {
            events.Add("second");
            return Task.CompletedTask;
        });
        await Task.Yield();
        Assert.Equal(["first starts"], events);

        release.SetResult();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);

        Assert.Equal(["first starts", "first ends", "second"], events);
    }

    /// <summary>A failed send is reported and does not block the next one.</summary>
    [Fact]
    public async Task AFailedSendDoesNotBlockTheNext()
    {
        List<string> failures = [];
        var line = new RequestLine(exception => failures.Add(exception.Message));
        bool second = false;

        await line.EnqueueAsync(() => throw new InvalidOperationException("broken"));
        await line.EnqueueAsync(() =>
        {
            second = true;
            return Task.CompletedTask;
        }).WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);

        Assert.Equal(["broken"], failures);
        Assert.True(second);
    }
}
