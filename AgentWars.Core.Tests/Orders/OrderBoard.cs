using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Shared setup of the order tests.</summary>
/// <remarks>
/// <para>Purpose: Builds a small land map with a ring of water around it and a match of three seats on it: a human, an AI and a second human.</para>
/// <para>When to use: By the order tests.</para>
/// <para>Expected outcome: Maps and states that tests change with `with`.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderBoard
{
    /// <summary>The hex in the middle of the board.</summary>
    /// <remarks>
    /// <para>Purpose: Every test starts from here.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: A hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell Center => MovementBoard.Center;

    /// <summary>Builds the board.</summary>
    /// <remarks>
    /// <para>Purpose: A disk of land of the given radius, and a ring of water around it.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: The map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radius">The radius of the land.</param>
    public static GameMap Map(int radius = 4)
    {
        IEnumerable<StrategicHex> land = HexGrid.Disk(Center, radius).Select(cell => MovementBoard.Land(cell));
        IEnumerable<StrategicHex> water = HexGrid.Disk(Center, radius + 1).Except(HexGrid.Disk(Center, radius)).Select(cell => MovementBoard.Water(cell));
        return MovementBoard.Create(land.Concat(water)).Map;
    }

    /// <summary>Builds the seat of a side.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the seat the side code of its kind and number, with no home.</para>
    /// <para>When to use: By State.</para>
    /// <para>Expected outcome: The seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The seat number from 1.</param>
    /// <param name="kind">The kind of seat.</param>
    /// <param name="side">The side number within the kind.</param>
    private static MatchSeat Seat(int number, SeatKind kind, int side) =>
        new(new SeatId(number), kind, new SideCode(kind, side), new HomeRegion("none", "None", []), null);

    /// <summary>Builds a match on a board.</summary>
    /// <remarks>
    /// <para>Purpose: Three seats: seat 1 is human h1, seat 2 is AI a1 and seat 3 is human h2.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units.</param>
    /// <param name="fog">Whether fog is on.</param>
    public static MatchState State(IEnumerable<MatchUnit> units, bool fog = false) =>
        new("test_map", 1u, new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), fog), [Seat(1, SeatKind.Human, 1), Seat(2, SeatKind.Ai, 1), Seat(3, SeatKind.Human, 2)], [.. units]);

    /// <summary>Makes a unit of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1, 2 or 3 as in State.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state whose seat to use.</param>
    /// <param name="seat">The seat number from 1.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="ordinal">The number among units of that type.</param>
    /// <param name="cell">The hex.</param>
    public static MatchUnit Unit(MatchState state, int seat, UnitType type, int ordinal, HexCell cell)
    {
        MatchSeat found = state.Seats[seat - 1];
        return new MatchUnit(new UnitId(found.Code, type, ordinal), Owner.Of(found.Id), cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), ordinal);
    }

    /// <summary>Starts a state with units of the given seats.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the seats first so units can use their codes.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog is on.</param>
    /// <param name="units">The units as seat, type, ordinal and hex.</param>
    public static MatchState With(bool fog, params (int Seat, UnitType Type, int Ordinal, HexCell Cell)[] units)
    {
        MatchState empty = State([], fog);
        return empty with { Units = [.. units.Select(unit => Unit(empty, unit.Seat, unit.Type, unit.Ordinal, unit.Cell))] };
    }

    /// <summary>Gives the owner of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1, 2 or 3.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: The owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat number from 1.</param>
    public static Owner OwnerOf(MatchState state, int seat) => Owner.Of(state.Seats[seat - 1].Id);

    /// <summary>Lists the cells at an exact distance from the center.</summary>
    /// <remarks>
    /// <para>Purpose: A cell far from the start for routes and posts.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: The cells in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The distance.</param>
    public static HexCell[] Ring(int distance) => [.. HexGrid.Disk(Center, distance).Except(HexGrid.Disk(Center, distance - 1)).Order()];

    /// <summary>Reads the order of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Fails the test when the unit has none.</para>
    /// <para>When to use: By the order tests.</para>
    /// <para>Expected outcome: The order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="unit">The unit.</param>
    public static StandingOrder OrderOf(MatchState state, UnitId unit) => state.StandingOrders[unit];
}
