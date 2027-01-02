using AgentWars.Core.Consultations;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>The timer that holds back a status change of the commanders, at the very end of its gap.</summary>
/// <remarks>
/// <para>Purpose: Proves that a pause of the computer between two reads of the clock cannot end the match, and that a timer that fires at once does not stop later ones.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes on a clock that the test moves.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases use.</param>
public sealed class CommanderStatusFeedTimerTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Makes a feed for one client in seat 1 and one AI seat, which has sent its first status.</summary>
    /// <param name="clock">The clock of the feed.</param>
    private (CommanderStatusFeed Feed, CommanderStatusBoard Board, int[] Wakes) Start(PausingClock clock)
    {
        SeatList seats = SessionTestHarness.SeatsFor("HA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        var claims = new SeatClaims(new SessionSeats(seats), null, new PlayerRegister());
        InProcessConnection link = InProcessConnection.Create();
        var client = new ClientConnection(link.HostEnd, _ => Task.CompletedTask, TimeProvider.System);
        client.Start();
        claims.TryClaim(client, new SeatId(1));
        var board = new CommanderStatusBoard(null, clock);
        var roster = new CommanderRoster(null, null, null, ConsultMode.Events, true, board);
        int[] wakes = [0];
        var feed = new CommanderStatusFeed(match, claims, new Observers(), roster, clock, () => wakes[0]++);
        feed.Poll();
        return (feed, board, wakes);
    }

    /// <summary>A pause that outlasts the gap, right after the feed saw that the gap had not passed, still sets a timer that can be set.</summary>
    [Fact]
    public void APauseAtTheEndOfTheGapDoesNotFailThePoll()
    {
        var clock = new PausingClock();
        (CommanderStatusFeed feed, CommanderStatusBoard board, int[] wakes) = Start(clock);
        board.AddCost(new SeatId(2), 0.5);
        clock.Now = TimeSpan.FromMilliseconds(499);
        clock.PauseAfterRead = TimeSpan.FromMilliseconds(18);

        feed.Poll();

        Assert.Equal(TimeSpan.FromMilliseconds(1), clock.LastDue);
        clock.Fire!();
        Assert.Equal(1, wakes[0]);
    }

    /// <summary>A timer that fires before its creation has returned leaves the feed able to set the next one.</summary>
    [Fact]
    public void ATimerThatFiresAtOnceDoesNotBlockTheNext()
    {
        var clock = new PausingClock { FiresAtOnce = true };
        (CommanderStatusFeed feed, CommanderStatusBoard board, int[] wakes) = Start(clock);
        board.AddCost(new SeatId(2), 0.5);
        clock.Now = TimeSpan.FromMilliseconds(499);

        feed.Poll();
        feed.Woken();
        feed.Poll();

        Assert.Equal(2, wakes[0]);
    }

    /// <summary>A clock that can move on between two reads, as when the computer pauses the thread, and whose timers can fire at once.</summary>
    /// <remarks>
    /// <para>Purpose: Makes two rare timings happen every time.</para>
    /// <para>When to use: In the cases of this file.</para>
    /// <para>Expected outcome: A due time is refused exactly when the system's clock refuses it.</para>
    /// <para>Exceptions: An argument out of range exception for a negative due time that is not the infinite one.</para>
    /// </remarks>
    private sealed class PausingClock : TimeProvider
    {
        /// <summary>The time since the clock was made.</summary>
        public TimeSpan Now { get; set; }

        /// <summary>How far the clock moves after each read of the timestamp.</summary>
        public TimeSpan PauseAfterRead { get; set; }

        /// <summary>Whether a timer calls back while it is being set.</summary>
        public bool FiresAtOnce { get; init; }

        /// <summary>The last finite due time that a timer was given.</summary>
        public TimeSpan? LastDue { get; private set; }

        /// <summary>Calls the callback of the last timer.</summary>
        public Action? Fire { get; private set; }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            long read = Now.Ticks;
            Now += PauseAfterRead;
            return read;
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Fire = () => callback(state);
            var timer = new PausingTimer(this);
            timer.Change(dueTime, period);
            return timer;
        }

        /// <summary>A timer that fires when the test says so, or at once.</summary>
        /// <param name="clock">The clock that made it.</param>
        private sealed class PausingTimer(PausingClock clock) : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                ArgumentOutOfRangeException.ThrowIfLessThan((long)dueTime.TotalMilliseconds, -1, nameof(dueTime));
                if (dueTime == Timeout.InfiniteTimeSpan)
                {
                    return true;
                }

                clock.LastDue = dueTime;
                if (clock.FiresAtOnce)
                {
                    clock.Fire!();
                }

                return true;
            }

            public void Dispose()
            {
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
