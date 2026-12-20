using System.Collections.Concurrent;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Clocks;

namespace AgentWars.Host.Tests.Sessions.Clocks;

/// <summary>Checks one countdown of the session on a clock that the test moves.</summary>
/// <remarks>
/// <para>Purpose: A countdown must end once, stop and go on with the time that was left, and never act on an old start.</para>
/// <para>When to use: Runs with the host tests. Every wait is for a condition.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SessionClockTests
{
    /// <summary>The countdown posts one event when its time has passed, and not before.</summary>
    [Fact]
    public async Task ItPostsOneEventWhenItsTimeHasPassed()
    {
        var time = new ManualTimeProvider();
        var posted = new ConcurrentQueue<SessionEvent>();
        var clock = new SessionClock(ClockSlot.Turn, time, Collect(posted));

        clock.Start(TimeSpan.FromSeconds(30));
        await WaitUntilAsync(() => time.WaitingTimers >= 1);
        time.Advance(TimeSpan.FromSeconds(29));
        Assert.Empty(posted);
        time.Advance(TimeSpan.FromSeconds(1));
        await WaitUntilAsync(() => !posted.IsEmpty);

        var elapsed = Assert.IsType<ClockElapsed>(Assert.Single(posted));
        Assert.True(clock.Take(elapsed));
        Assert.False(clock.Running);
        Assert.Equal(TimeSpan.Zero, clock.Remaining);
        Assert.True(clock.Active);
        Assert.False(clock.Take(elapsed));
    }

    /// <summary>A stop keeps the time that was left, and going on lets exactly that much run.</summary>
    [Fact]
    public async Task AStopKeepsTheTimeThatWasLeft()
    {
        var time = new ManualTimeProvider();
        var posted = new ConcurrentQueue<SessionEvent>();
        var clock = new SessionClock(ClockSlot.Turn, time, Collect(posted));
        clock.Start(TimeSpan.FromSeconds(100));
        await WaitUntilAsync(() => time.WaitingTimers >= 1);
        time.Advance(TimeSpan.FromSeconds(40));

        clock.Stop();
        time.Advance(TimeSpan.FromMinutes(10));

        Assert.Empty(posted);
        Assert.False(clock.Running);
        Assert.Equal(TimeSpan.FromSeconds(60), clock.Remaining);
        clock.Resume();
        await WaitUntilAsync(() => time.WaitingTimers >= 1);
        time.Advance(TimeSpan.FromSeconds(59));
        Assert.Empty(posted);
        time.Advance(TimeSpan.FromSeconds(1));
        await WaitUntilAsync(() => !posted.IsEmpty);
        Assert.True(clock.Take(Assert.IsType<ClockElapsed>(Assert.Single(posted))));
    }

    /// <summary>An event of a start that was stopped, restarted or cleared is stale.</summary>
    [Fact]
    public async Task AnEventOfAnOlderStartIsStale()
    {
        var time = new ManualTimeProvider();
        var posted = new ConcurrentQueue<SessionEvent>();
        var clock = new SessionClock(ClockSlot.Beat, time, Collect(posted));
        clock.Start(TimeSpan.FromSeconds(10));
        await WaitUntilAsync(() => time.WaitingTimers >= 1);
        var old = new ClockElapsed(ClockSlot.Beat, 2);

        clock.Start(TimeSpan.FromSeconds(10));
        Assert.False(clock.Take(old));
        clock.Clear();

        Assert.False(clock.Active);
        Assert.Equal(TimeSpan.Zero, clock.Total);
        time.Advance(TimeSpan.FromMinutes(1));
        await Task.Yield();
        Assert.Empty(posted);
    }

    /// <summary>An event of another slot is never taken.</summary>
    [Fact]
    public void AnEventOfAnotherSlotIsNotTaken()
    {
        var clock = new SessionClock(ClockSlot.Offer, new ManualTimeProvider(), _ => Task.CompletedTask);
        clock.Start(TimeSpan.FromSeconds(1));

        Assert.False(clock.Take(new ClockElapsed(ClockSlot.Turn, 1)));
    }

    /// <summary>A beat or an offer gets a quarter of the turn time, between 30 seconds and 2 minutes.</summary>
    /// <param name="minutes">The turn timer option.</param>
    /// <param name="seconds">The expected length of a beat clock in seconds.</param>
    [Theory]
    [InlineData(2, 30)]
    [InlineData(3, 45)]
    [InlineData(5, 75)]
    [InlineData(10, 120)]
    [InlineData(15, 120)]
    public void AQuarterOfTheTurnIsKeptBetweenThirtySecondsAndTwoMinutes(int minutes, int seconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(seconds), ClockLengths.Quarter(minutes));
        Assert.Equal(TimeSpan.FromMinutes(minutes), ClockLengths.Turn(minutes));
    }

    /// <summary>Makes the function that keeps what a countdown posts.</summary>
    /// <param name="posted">Receives the events.</param>
    private static Func<SessionEvent, Task> Collect(ConcurrentQueue<SessionEvent> posted) => sessionEvent =>
    {
        posted.Enqueue(sessionEvent);
        return Task.CompletedTask;
    };

    /// <summary>Waits for a condition, up to a limit that only catches a hang.</summary>
    /// <param name="condition">The condition.</param>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "The condition did not come true.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>A clock that was stopped after its time ran out, but before the loop handled it, still ends after a resume.</summary>
    /// <remarks>
    /// <para>Purpose: A pause can be handled between the zero of a clock and its event. The clock would otherwise never end, and the turn would wait for ever.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The resumed clock posts a new event that counts.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AClockStoppedAtZeroEndsAfterAResume()
    {
        var time = new ManualTimeProvider();
        var posted = new ConcurrentQueue<SessionEvent>();
        var clock = new SessionClock(ClockSlot.Turn, time, Collect(posted));
        clock.Start(TimeSpan.FromSeconds(10));
        await WaitUntilAsync(() => time.WaitingTimers >= 1);
        time.Advance(TimeSpan.FromSeconds(10));
        await WaitUntilAsync(() => posted.Count == 1);

        clock.Stop();
        Assert.False(clock.Take(Assert.IsType<ClockElapsed>(posted.Single())));
        clock.Resume();
        await WaitUntilAsync(() =>
        {
            time.Advance(TimeSpan.FromMilliseconds(1));
            return posted.Count == 2;
        });

        Assert.True(clock.Take(Assert.IsType<ClockElapsed>(posted.Last())));
    }
}
