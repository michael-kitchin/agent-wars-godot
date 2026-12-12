using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Commanders;

/// <summary>Tests the scripted order choice.</summary>
/// <remarks>
/// <para>Purpose: Proves the script rotates through units and steps toward the middle.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StubOrderScriptTests
{
    /// <summary>The script moves the unit chosen by the turn number one cell toward the middle.</summary>
    /// <remarks>
    /// <para>Purpose: Proves rotation and direction.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Turn 2 moves the second unit from cell 2 to 3 on a 12-cell line, and a unit past the middle moves down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StepsTowardTheMiddle()
    {
        var seat = new SeatId(1);
        ImmutableArray<GameUnit> units = [new GameUnit("seat1-unit1", seat, 1), new GameUnit("seat1-unit2", seat, 2)];

        Assert.Equal([new MoveOrder("seat1-unit2", 3)], StubOrderScript.ChooseOrders(new SeatView(seat, 2, 12, units, [], null)));
        Assert.Equal([new MoveOrder("seat1-unit1", 8)], StubOrderScript.ChooseOrders(new SeatView(seat, 1, 12, [new GameUnit("seat1-unit1", seat, 9)], [], null)));
    }

    /// <summary>A unit already at the middle and a seat with no units give no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the script never makes an illegal or empty move.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: An empty list in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOrdersAtTheMiddleOrWithoutUnits()
    {
        var seat = new SeatId(1);

        Assert.Empty(StubOrderScript.ChooseOrders(new SeatView(seat, 1, 12, [new GameUnit("seat1-unit1", seat, 6)], [], null)));
        Assert.Empty(StubOrderScript.ChooseOrders(new SeatView(seat, 1, 12, [], [], null)));
    }
}
