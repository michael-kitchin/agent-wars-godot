using System.Collections.Immutable;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the order checks.</summary>
/// <remarks>
/// <para>Purpose: Proves each problem is found, in order, and that hidden units are not revealed.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderGuardsTests
{
    /// <summary>The two-seat starting state the tests check against.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every test the same starting point.</para>
    /// <para>When to use: Read by each test.</para>
    /// <para>Expected outcome: A state on turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameState _state = StubScenario.CreateInitialState(SeatList.Create(SeatKind.Human, SeatKind.Ai));

    /// <summary>The seat that gives the orders in the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names the sender of every envelope.</para>
    /// <para>When to use: Read by each test.</para>
    /// <para>Expected outcome: The ID seat1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SeatId _seat = new(1);

    /// <summary>Wraps orders for seat1 on turn 1.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test short.</para>
    /// <para>When to use: Called by tests that need an envelope.</para>
    /// <para>Expected outcome: An envelope holding the orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OrderEnvelope Envelope(params MoveOrder[] orders) => new(_seat, 1, [.. orders]);

    /// <summary>A legal move has no problem.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the happy path.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LegalMoveHasNoProblem() =>
        Assert.Null(OrderGuards.FindProblem(_state, Envelope(new MoveOrder("seat1-unit3", 4))));

    /// <summary>An empty order list has no problem.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that giving no orders is legal.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOrdersIsLegal() => Assert.Null(OrderGuards.FindProblem(_state, Envelope()));

    /// <summary>A missing list and a null entry are reported before anything reads the list.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a hostile message cannot crash the host.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: A problem for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingListAndNullEntryAreProblems()
    {
        Assert.NotNull(OrderGuards.FindProblem(_state, new OrderEnvelope(_seat, 1, default)));
        Assert.NotNull(OrderGuards.FindProblem(_state, new OrderEnvelope(_seat, 1, [null!])));
    }

    /// <summary>Orders for another turn are a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Proves stale orders are caught.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: A problem that mentions the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WrongTurnIsAProblem() =>
        Assert.Contains("turn", OrderGuards.FindProblem(_state, new OrderEnvelope(_seat, 2, [])), StringComparison.Ordinal);

    /// <summary>Two orders for one unit are a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a unit gets at most one order each turn.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: A problem that mentions the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoOrdersForOneUnitIsAProblem() =>
        Assert.Contains("more than one", OrderGuards.FindProblem(_state, Envelope(new MoveOrder("seat1-unit3", 4), new MoveOrder("seat1-unit3", 4))), StringComparison.Ordinal);

    /// <summary>Another seat's unit and an unknown unit give identical text that does not repeat the ID.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host does not reveal whether a hidden unit exists.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Equal messages without the sent IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForeignAndUnknownUnitsLookTheSame()
    {
        string? foreign = OrderGuards.FindProblem(_state, Envelope(new MoveOrder("seat2-unit1", 6)));
        string? unknown = OrderGuards.FindProblem(_state, Envelope(new MoveOrder("nobody-unit1", 6)));

        Assert.NotNull(foreign);
        Assert.Equal(foreign, unknown);
        Assert.DoesNotContain("seat2-unit1", foreign, StringComparison.Ordinal);
    }

    /// <summary>A move off the line or of the wrong length is a problem, even for extreme cells.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the step check uses wide arithmetic.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: A problem in each case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0, -1)]
    [InlineData(2, 12)]
    [InlineData(2, 5)]
    [InlineData(2, 2)]
    [InlineData(2, int.MinValue)]
    [InlineData(2, int.MaxValue)]
    public void BadStepIsAProblem(int from, int to)
    {
        GameState state = _state with { Units = [new GameUnit("seat1-unit1", _seat, from)], CellCount = 12 };

        Assert.NotNull(OrderGuards.FindProblem(state, Envelope(new MoveOrder("seat1-unit1", to))));
    }
}
