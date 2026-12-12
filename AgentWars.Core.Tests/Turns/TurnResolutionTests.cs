using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Tests how a turn resolves.</summary>
/// <remarks>
/// <para>Purpose: Proves that moves apply together, a storm stops them, and one number is drawn each turn.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnResolutionTests
{
    /// <summary>The two-seat starting state the tests resolve.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every test the same starting point.</para>
    /// <para>When to use: Read by each test.</para>
    /// <para>Expected outcome: A state on turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameState _state = StubScenario.CreateInitialState(SeatList.Create(SeatKind.Human, SeatKind.Ai));

    /// <summary>Two envelopes that each move one unit one cell.</summary>
    /// <remarks>
    /// <para>Purpose: Gives tests legal orders from both seats.</para>
    /// <para>When to use: Called by tests that need orders.</para>
    /// <para>Expected outcome: An array of two legal envelopes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static OrderEnvelope[] BothSeatsMove() =>
    [
        new(new SeatId(1), 1, [new MoveOrder("seat1-unit3", 4)]),
        new(new SeatId(2), 1, [new MoveOrder("seat2-unit1", 6)]),
    ];

    /// <summary>Both seats' moves apply together on a normal roll.</summary>
    /// <remarks>
    /// <para>Purpose: Proves simultaneous resolution, the roll record and the turn counter.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Both units move, the turn is 2 and the roll is 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MovesApplyTogether()
    {
        var random = new ScriptedRandomSource(0.5);

        GameState next = TurnResolution.Resolve(_state, BothSeatsMove(), random);

        Assert.Equal(2, next.TurnNumber);
        Assert.Equal(4, next.LastRoll);
        Assert.Equal(4, next.Units.Single(unit => unit.Id == "seat1-unit3").Cell);
        Assert.Equal(6, next.Units.Single(unit => unit.Id == "seat2-unit1").Cell);
        Assert.Equal(_state.Units.Select(unit => unit.Id), next.Units.Select(unit => unit.Id));
    }

    /// <summary>A roll of 1 stops every move.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the storm rule.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: No unit changes cell, and the roll is 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RollOfOneStopsMoves()
    {
        GameState next = TurnResolution.Resolve(_state, BothSeatsMove(), new ScriptedRandomSource(0.0));

        Assert.Equal(1, next.LastRoll);
        Assert.Equal(_state.Units.Select(unit => unit.Cell), next.Units.Select(unit => unit.Cell));
    }

    /// <summary>One number is drawn each turn, even with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the random sequence stays in step.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Exactly one draw per resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DrawsOnceEvenWithoutOrders()
    {
        var random = new ScriptedRandomSource(0.5);

        TurnResolution.Resolve(_state, [], random);

        Assert.Equal(1, random.Draws);
    }

    /// <summary>An envelope with a problem is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves resolution never applies illegal orders.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: An ArgumentException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IllegalEnvelopeThrows() =>
        Assert.Throws<ArgumentException>(() => TurnResolution.Resolve(
            _state, [new OrderEnvelope(new SeatId(1), 1, [new MoveOrder("seat2-unit1", 6)])], new ScriptedRandomSource(0.5)));
}
