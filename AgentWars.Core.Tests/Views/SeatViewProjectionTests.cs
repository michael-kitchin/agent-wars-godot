using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Tests the fog rules of the stub game.</summary>
/// <remarks>
/// <para>Purpose: Proves a seat sees its own units and enemies within one cell, and nothing else.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatViewProjectionTests
{
    /// <summary>Builds a state with one unit for seat1 on cell 5 and one for seat2 on the given cell.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the setup of the fog tests.</para>
    /// <para>When to use: Called by the tests below.</para>
    /// <para>Expected outcome: A state on turn 3 with a roll of 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static GameState StateWithEnemyAt(int enemyCell) => new(
        3, 12, [new GameUnit("seat1-unit1", new SeatId(1), 5), new GameUnit("seat2-unit1", new SeatId(2), enemyCell)], 4);

    /// <summary>An enemy at distance 1 is visible and one at distance 2 is not.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the sight range on both sides of a unit.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Visible for cells 4 and 6, hidden for 3 and 7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(4, true)]
    [InlineData(6, true)]
    [InlineData(5, true)]
    [InlineData(3, false)]
    [InlineData(7, false)]
    public void SightReachesOneCell(int enemyCell, bool visible)
    {
        SeatView view = SeatViewProjection.ProjectFor(StateWithEnemyAt(enemyCell), new SeatId(1));

        Assert.Equal(visible, view.VisibleEnemyUnits.Length == 1);
    }

    /// <summary>Sight from any own unit counts.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a second unit extends what the seat sees.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: The far enemy is visible through the second unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SightFromAnyOwnUnitCounts()
    {
        GameState state = new(1, 12, [
            new GameUnit("seat1-unit1", new SeatId(1), 1),
            new GameUnit("seat1-unit2", new SeatId(1), 9),
            new GameUnit("seat2-unit1", new SeatId(2), 10)], null);

        SeatView view = SeatViewProjection.ProjectFor(state, new SeatId(1));

        Assert.Equal(["seat2-unit1"], view.VisibleEnemyUnits.Select(unit => unit.Id));
        Assert.Equal(["seat1-unit1", "seat1-unit2"], view.OwnUnits.Select(unit => unit.Id));
    }

    /// <summary>The same state gives each of two seats only its own side of the fog.</summary>
    /// <remarks>
    /// <para>Purpose: Proves views are per seat and carry the public facts.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Seat1 sees nothing of seat2 at distance 3 and neither sees the other's hidden unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachSeatSeesOnlyItsOwnSide()
    {
        GameState state = StateWithEnemyAt(8);

        SeatView first = SeatViewProjection.ProjectFor(state, new SeatId(1));
        SeatView second = SeatViewProjection.ProjectFor(state, new SeatId(2));

        Assert.Equal(["seat1-unit1"], first.OwnUnits.Select(unit => unit.Id));
        Assert.Empty(first.VisibleEnemyUnits);
        Assert.Equal(["seat2-unit1"], second.OwnUnits.Select(unit => unit.Id));
        Assert.Empty(second.VisibleEnemyUnits);
        Assert.Equal((3, 12, 4), (first.TurnNumber, first.CellCount, first.LastRoll));
    }
}
