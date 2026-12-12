using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.State;

/// <summary>Tests the stub game's starting state.</summary>
/// <remarks>
/// <para>Purpose: Proves unit names, owners and cells for two, four and six seats.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StubScenarioTests
{
    /// <summary>Two seats start with three units each on a twelve-cell line.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the layout formula.</para>
    /// <para>When to use: Run it after a change to the starting layout.</para>
    /// <para>Expected outcome: Units on cells 1 to 3 and 7 to 9, and no roll.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSeatsStartApart()
    {
        GameState state = StubScenario.CreateInitialState(SeatList.Create(SeatKind.Human, SeatKind.Ai));

        Assert.Equal(1, state.TurnNumber);
        Assert.Equal(12, state.CellCount);
        Assert.Null(state.LastRoll);
        Assert.Equal(
            ["seat1-unit1:1", "seat1-unit2:2", "seat1-unit3:3", "seat2-unit1:7", "seat2-unit2:8", "seat2-unit3:9"],
            state.Units.Select(unit => $"{unit.Id}:{unit.Cell}"));
    }

    /// <summary>Four seats make a 24-cell line and twelve units.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the layout scales with the seat list.</para>
    /// <para>When to use: Run it after a change to the starting layout.</para>
    /// <para>Expected outcome: The last unit is seat4-unit3 on cell 21.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FourSeatsMakeALongerLine()
    {
        GameState state = StubScenario.CreateInitialState(
            SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai));

        Assert.Equal(24, state.CellCount);
        Assert.Equal(12, state.Units.Length);
        Assert.Equal(new GameUnit("seat4-unit3", new SeatId(4), 21), state.Units[^1]);
    }

    /// <summary>Six seats, the shared ceiling, make a 36-cell line and eighteen units.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the layout still holds at the largest seat count.</para>
    /// <para>When to use: Run it after a change to the starting layout or the seat ceiling.</para>
    /// <para>Expected outcome: The last unit is seat6-unit3 on cell 33.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsMakeTheLongestLine()
    {
        GameState state = StubScenario.CreateInitialState(
            SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai));

        Assert.Equal(36, state.CellCount);
        Assert.Equal(18, state.Units.Length);
        Assert.Equal(new GameUnit("seat6-unit3", new SeatId(6), 33), state.Units[^1]);
    }
}
