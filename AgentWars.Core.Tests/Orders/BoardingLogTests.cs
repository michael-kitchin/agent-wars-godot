using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.ModelCalls;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the log line of the boardings that a turn plays.</summary>
/// <remarks>
/// <para>Purpose: A model's boarding rows are first checked when the turn resolves, so this line is the only sign in the log that a commander tried to move units by sea.</para>
/// <para>When to use: Run with the Core tests. It shares the logger, so it runs apart from the other tests that capture it.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class BoardingLogTests : IDisposable
{
    private static readonly SeatId Seat = new(2);
    private readonly KeyStaysHiddenTests.CapturingSink _sink = new();

    /// <summary>Captures the log for the case.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case read the lines it wrote.</para>
    /// <para>When to use: By the test runner, before each case.</para>
    /// <para>Expected outcome: The log goes to the sink at info level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BoardingLogTests() => GameLog.Configure(LogLevel.Info, _sink);

    /// <summary>Gives the log back.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the logger as the other tests expect it.</para>
    /// <para>When to use: By the test runner, after each case.</para>
    /// <para>Expected outcome: No sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Counts the rows done and dropped.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit carries two infantry and no armor, so two of four rows board.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: One line for the seat with 2 boarded and 2 dropped.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheRowsDoneAndDroppedAreCounted()
    {
        MatchState state = CargoBoard.State((2, UnitType.Air, 1, CargoBoard.Inland), (2, UnitType.Infantry, 1, CargoBoard.Inland), (2, UnitType.Infantry, 2, CargoBoard.Inland), (2, UnitType.Infantry, 3, CargoBoard.Inland), (2, UnitType.Armor, 1, CargoBoard.Inland));
        UnitId carrier = CargoBoard.Id(state, 2, UnitType.Air, 1);

        _ = BoardingRules.Apply(CargoBoard.Map(), state, Seat, [
            new BoardingOrder(CargoBoard.Id(state, 2, UnitType.Infantry, 1), carrier),
            new BoardingOrder(CargoBoard.Id(state, 2, UnitType.Infantry, 2), carrier),
            new BoardingOrder(CargoBoard.Id(state, 2, UnitType.Infantry, 3), carrier),
            new BoardingOrder(CargoBoard.Id(state, 2, UnitType.Armor, 1), carrier)]);

        Assert.Contains(_sink.Lines, line => line.Contains($"Boardings of {Seat} on turn {state.TurnNumber}: 2 boarded, 2 dropped", StringComparison.Ordinal));
    }

    /// <summary>Writes nothing for a seat with no boarding rows.</summary>
    /// <remarks>
    /// <para>Purpose: Most seats board nothing on most turns, and a line for each would bury the ones that do.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No boarding line.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoRowsWriteNoLine()
    {
        MatchState state = CargoBoard.State((2, UnitType.Infantry, 1, CargoBoard.Inland));

        _ = BoardingRules.Apply(CargoBoard.Map(), state, Seat, []);

        Assert.DoesNotContain(_sink.Lines, line => line.Contains("Boardings of", StringComparison.Ordinal));
    }
}
