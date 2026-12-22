using AgentWars.Core.Tests.Support;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks the token bucket that slows a client that sends too fast.</summary>
/// <remarks>
/// <para>Purpose: A client over 40 requests a second is slowed and not cut off, and it recovers. All on a clock that the test moves.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RequestRateTests
{
    /// <summary>A burst of 400 passes at once and the next request has to wait for a token.</summary>
    [Fact]
    public void ABurstOf400PassesAndTheNextOneWaits()
    {
        var clock = new ManualTimeProvider();
        var rate = new RequestRate(clock);

        for (int index = 0; index < 400; index++)
        {
            Assert.Equal(TimeSpan.Zero, rate.TryTake());
        }

        TimeSpan wait = rate.TryTake();
        Assert.InRange(wait.TotalMilliseconds, 24, 26);
    }

    /// <summary>Time brings the tokens back at 40 a second, and never past the burst.</summary>
    [Fact]
    public void TokensComeBackAtFortyASecondAndStopAtTheBurst()
    {
        var clock = new ManualTimeProvider();
        var rate = new RequestRate(clock);
        for (int index = 0; index < 400; index++)
        {
            rate.TryTake();
        }

        clock.Advance(TimeSpan.FromSeconds(1));
        int passed = 0;
        while (rate.TryTake() == TimeSpan.Zero)
        {
            passed++;
        }

        Assert.Equal(40, passed);
        clock.Advance(TimeSpan.FromHours(1));
        passed = 0;
        while (rate.TryTake() == TimeSpan.Zero)
        {
            passed++;
        }

        Assert.Equal(400, passed);
    }

    /// <summary>A waiting call returns when the clock reaches the time of the next token, and not before.</summary>
    [Fact]
    public async Task AWaitingCallGoesOnWhenTheClockMoves()
    {
        var clock = new ManualTimeProvider();
        var rate = new RequestRate(clock);
        for (int index = 0; index < 400; index++)
        {
            rate.TryTake();
        }

        Task waiting = rate.WaitAsync(TestContext.Current.CancellationToken);
        Assert.False(waiting.IsCompleted);

        clock.Advance(TimeSpan.FromMilliseconds(26));

        await waiting.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
    }
}
