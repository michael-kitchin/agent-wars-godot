using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks the order in which a hosted match gathers the orders of the seats that a model leads.</summary>
/// <remarks>
/// <para>Purpose: Gathering changes the state and the next seat sees that change, so the order must not depend on how the set of led seats happens to enumerate. The shared logger is process-wide, so the class runs in the logger collection.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Every led seat is gathered once, in seat order, however the seats were given.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
[Collection("SharedLogger")]
public sealed class HostedMatchGatherOrderTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>Every line that the logger wrote during the test.</summary>
    /// <remarks>
    /// <para>Purpose: The gather logs one line for each seat, so the lines show the order.</para>
    /// <para>When to use: After the turn is resolved.</para>
    /// <para>Expected outcome: Lines in the order they were written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<string> _lines = [];

    /// <summary>Puts the game log back to its default.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the sink from receiving lines of other tests.</para>
    /// <para>When to use: xUnit calls it after each test.</para>
    /// <para>Expected outcome: The log is at info level with no sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Gives the led seats from the highest number to the lowest and resolves a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the gather walks the match's seats in seat order and not the led set's own order.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The gather lines name seats 2, 3 and 4 once each, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LedSeatsAreGatheredInSeatOrder()
    {
        SeatList seats = SessionTestHarness.SeatsFor("HAAA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        match.SetLedSeats([new SeatId(4), new SeatId(3), new SeatId(2)]);
        GameLog.Configure(LogLevel.Debug, new ListSink(_lines));

        match.Resolve(new Dictionary<SeatId, AgentWars.Core.Orders.OrderSet>());

        string[] gathered = [.. _lines.Where(line => line.Contains("Gathering the orders of", StringComparison.Ordinal))];
        Assert.Equal(3, gathered.Length);
        Assert.Contains("seat2", gathered[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("seat3", gathered[1], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("seat4", gathered[2], StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A sink that appends each line to a list.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the test read what the match logged.</para>
    /// <para>When to use: Pass it to <see cref="GameLog.Configure"/>.</para>
    /// <para>Expected outcome: The lines are in the list in the order of the calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The list that receives the lines.</param>
    private sealed class ListSink(List<string> lines) : ILogSink
    {
        /// <summary>Keeps one line.</summary>
        /// <remarks>
        /// <para>Contract: The match resolves on the test's own thread, so no lock is needed.</para>
        /// <para>When to use: Called by the logger.</para>
        /// <para>Expected outcome: The line is appended.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="level">The level.</param>
        /// <param name="line">The text.</param>
        public void Write(LogLevel level, string line) => lines.Add(line);
    }
}
