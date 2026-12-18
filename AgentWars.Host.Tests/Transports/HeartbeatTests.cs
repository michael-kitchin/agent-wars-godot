using AgentWars.Core.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Checks the clock of a heartbeat on its own.</summary>
/// <remarks>
/// <para>Purpose: Both ends of a connection rely on the same rules: a ping every 5 seconds, a loss after 20 seconds without a whole message, and no loss while this side holds back its reading. All on a clock that the test moves.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HeartbeatTests
{
    /// <summary>Twenty seconds of silence count as lost, and nineteen do not.</summary>
    [Fact]
    public void TwentySecondsOfSilenceAreLost()
    {
        var clock = new ManualTimeProvider();
        var heartbeat = new Heartbeat(clock);

        clock.Advance(TimeSpan.FromSeconds(19));
        Assert.False(heartbeat.IsLost());
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(heartbeat.IsLost());
    }

    /// <summary>A whole message starts the silence again from zero.</summary>
    [Fact]
    public void AMessageThatWasHeardStartsTheSilenceAgain()
    {
        var clock = new ManualTimeProvider();
        var heartbeat = new Heartbeat(clock);
        clock.Advance(TimeSpan.FromSeconds(19));

        heartbeat.Heard();
        clock.Advance(TimeSpan.FromSeconds(19));

        Assert.False(heartbeat.IsLost());
    }

    /// <summary>While this side holds back its reading nothing counts, and the silence starts from zero when it reads on.</summary>
    [Fact]
    public void HoldingBackReadingStopsTheClockAndResumingStartsItFromZero()
    {
        var clock = new ManualTimeProvider();
        var heartbeat = new Heartbeat(clock);

        heartbeat.Hold();
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.False(heartbeat.IsLost());
        heartbeat.Resume();
        clock.Advance(TimeSpan.FromSeconds(19));
        Assert.False(heartbeat.IsLost());
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(heartbeat.IsLost());
    }

    /// <summary>Bytes of a message that is still arriving keep the connection alive for as long as the message takes, up to the limit for one line.</summary>
    [Fact]
    public void ReceivedBytesCountAsASignOfLifeUntilTheLineTimeIsUp()
    {
        var clock = new ManualTimeProvider();
        var heartbeat = new Heartbeat(clock);
        long total = 0;

        // A line that arrives slowly: new bytes at every tick, and the line began at the first tick.
        for (int tick = 1; tick <= 24; tick++)
        {
            clock.Advance(Heartbeat.Interval);
            total += 1000;
            heartbeat.Observe(new ReceiveProgress(total, Partial: true));
            Assert.False(heartbeat.IsLost());
        }

        clock.Advance(Heartbeat.Interval);
        total += 1000;
        heartbeat.Observe(new ReceiveProgress(total, Partial: true));

        Assert.True(heartbeat.IsLost());
    }

    /// <summary>Many whole lines over a long time are never too slow, because a line that ends starts the line clock again.</summary>
    [Fact]
    public void LinesThatEndKeepTheLineClockFromRunning()
    {
        var clock = new ManualTimeProvider();
        var heartbeat = new Heartbeat(clock);
        long total = 0;

        for (int tick = 1; tick <= 100; tick++)
        {
            clock.Advance(Heartbeat.Interval);
            total += 1000;
            heartbeat.Observe(new ReceiveProgress(total, Partial: tick % 2 == 0));
            Assert.False(heartbeat.IsLost());
        }
    }

    /// <summary>A peer that sends nothing at all is still lost after 20 seconds, whatever its earlier bytes.</summary>
    [Fact]
    public void NoNewBytesAndNoMessageAreStillSilence()
    {
        var clock = new ManualTimeProvider();
        var heartbeat = new Heartbeat(clock);
        heartbeat.Observe(new ReceiveProgress(5000, Partial: true));

        clock.Advance(TimeSpan.FromSeconds(19));
        heartbeat.Observe(new ReceiveProgress(5000, Partial: true));
        Assert.False(heartbeat.IsLost());
        clock.Advance(TimeSpan.FromSeconds(1));
        heartbeat.Observe(new ReceiveProgress(5000, Partial: true));

        Assert.True(heartbeat.IsLost());
    }

    /// <summary>A pong measures the round trip once, and only for the last ping.</summary>
    [Fact]
    public void OnlyTheMatchingPongMeasuresTheRoundTripAndOnlyOnce()
    {
        var clock = new ManualTimeProvider();
        var heartbeat = new Heartbeat(clock);
        Assert.Null(heartbeat.RoundTrip);

        long first = heartbeat.NextPing();
        clock.Advance(TimeSpan.FromMilliseconds(40));
        heartbeat.Ponged(first + 7);
        Assert.Null(heartbeat.RoundTrip);
        heartbeat.Ponged(first);
        Assert.Equal(TimeSpan.FromMilliseconds(40), heartbeat.RoundTrip);
        clock.Advance(TimeSpan.FromSeconds(3));
        heartbeat.Ponged(first);

        Assert.Equal(TimeSpan.FromMilliseconds(40), heartbeat.RoundTrip);
    }

    /// <summary>A pong that nobody asked for changes nothing.</summary>
    [Fact]
    public void APongBeforeAnyPingChangesNothing()
    {
        var heartbeat = new Heartbeat(new ManualTimeProvider());

        heartbeat.Ponged(0);
        heartbeat.Ponged(1);

        Assert.Null(heartbeat.RoundTrip);
    }
}
