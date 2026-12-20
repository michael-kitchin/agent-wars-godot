using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Tables;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the stored plans of a turn that opened with a battle.</summary>
/// <remarks>
/// <para>Purpose: A load must find the plans exactly as they were written, and a state without plans must write no key, so such a file is the one that older programs wrote.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnPlansConfigTests
{
    /// <summary>Every field of every plan comes back, a null set of orders included.</summary>
    /// <remarks>
    /// <para>Purpose: The orders of a model-led seat may be null, and a built-in seat's orders hold every kind of order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The read plans equal the written ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePlansComeBackAsTheyWereWritten()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredStates.TwoSeats();
        HexCell[] cells = [.. map.Hexes.Values.Where(hex => hex.Terrain == AgentWars.Core.Terrain.TerrainKind.Plains).Select(hex => hex.Cell).Take(3)];
        var unit = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, 4);
        var other = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Naval, 9);
        OrderSet orders = new()
        {
            Boardings = [new BoardingOrder(unit, other)],
            Moves = [new UnitMove(unit, cells[0])],
            RangedAttacks = [new RangedAttack(unit, cells[1])],
            AirStrikes = [new AirStrike(other, cells[2], StrikeTarget.Units)],
            Ferries = [new FerryOrder(other, cells[0])],
            AirDrops = [new AirDropOrder(other, cells[1])],
            MissileLaunches = [new MissileLaunch(unit, cells[2])],
        };
        var plans = new TurnPlans(state.TurnNumber, [new SeatTurnPlan(new SeatId(1), true, false, null), new SeatTurnPlan(new SeatId(2), false, true, orders)]);

        MatchState read = StoredStates.RoundTrip(map, state with { TurnPlans = plans });

        Assert.NotNull(read.TurnPlans);
        Assert.Equal(plans.Turn, read.TurnPlans.Turn);
        Assert.Equal(2, read.TurnPlans.Seats.Length);
        Assert.Equal(new SeatTurnPlan(new SeatId(1), true, false, null), read.TurnPlans.Seats[0]);
        SeatTurnPlan second = read.TurnPlans.Seats[1];
        Assert.Equal((new SeatId(2), false, true), (second.Seat, second.Model, second.Standing));
        Assert.NotNull(second.Orders);
        Assert.Null(StateWalker.FirstDifference(orders, second.Orders));
    }

    /// <summary>A state without plans writes no key, and a state with an empty list writes one.</summary>
    /// <remarks>
    /// <para>Purpose: A missing key has a meaning, so only a turn that opened with a battle may write it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No pair for null, one pair for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKeyIsWrittenOnlyWhenThereAreTurnPlans()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredStates.TwoSeats();
        var group = new TurnPlansConfig();

        Assert.Empty(group.Write(map, state));
        KeyValuePair<string, string> pair = Assert.Single(group.Write(map, state with { TurnPlans = new TurnPlans(state.TurnNumber, []) }));
        Assert.Equal("turn_plans", pair.Key);
        Assert.Null(StoredStates.RoundTrip(map, state).TurnPlans);
        Assert.Empty(StoredStates.RoundTrip(map, state with { TurnPlans = new TurnPlans(state.TurnNumber, []) }).TurnPlans!.Seats);
    }

    /// <summary>A value with a missing, empty or repeated part is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A file that was changed outside the game must be refused as damaged, like any other bad value, and must not stop the load with another error.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A <see cref="MatchStorageException"/> for each text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="json">The damaged value.</param>
    [Theory]
    [InlineData("""{""")]
    [InlineData("""null""")]
    [InlineData("""{}""")]
    [InlineData("""{"turn":1}""")]
    [InlineData("""{"turn":1,"seats":[null]}""")]
    [InlineData("""{"turn":1,"seats":[{"seat":1},{"seat":1}]}""")]
    public void ADamagedValueIsRefused(string json)
    {
        GameMap map = StoredStates.Map("caribbean");
        var values = new Dictionary<string, string> { ["turn_plans"] = json };
        Assert.Throws<MatchStorageException>(() => new TurnPlansConfig().Read(values, map, StoredStates.TwoSeats()));
    }
}
