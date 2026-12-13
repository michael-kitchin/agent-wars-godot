using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds a small match with units placed for order checks.</summary>
/// <remarks>
/// <para>Purpose: Gives the order tests an air base, a hex to strike and the units of both seats.</para>
/// <para>When to use: By the order and secrecy tests.</para>
/// <para>Expected outcome: Seat 1 owns an air unit on an airport at the first home hex. Seat 2 is an AI seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record OrderFixture(GameMap Map, MatchState State, MatchUnit Air, HexCell Base)
{
    /// <summary>The seat that gives the orders.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1.</para>
    /// <para>When to use: In every case.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatId One { get; } = new(1);

    /// <summary>Starts the match and puts an air unit on an airport.</summary>
    /// <remarks>
    /// <para>Purpose: A base for strikes and drops.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: The fixture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog of war is on.</param>
    public static OrderFixture Start(bool fog)
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(fog, SeatKind.Human, SeatKind.Ai);
        HexCell home = opening.Seats[0].Home.Hexes[0];
        MatchUnit air = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Air, home, 61);
        MatchState state = opening with
        {
            Units = [.. opening.Units, air],
            Infrastructure = opening.Infrastructure.SetItem(home, new HexInfrastructure(1, 1, 1)),
        };
        return new OrderFixture(map, state, air, home);
    }

    /// <summary>Finds a land hex of the map at a distance from the base.</summary>
    /// <remarks>
    /// <para>Purpose: A target within or beyond the strike range.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The first land hex that is not the base and whose distance is in the range.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="near">True for a hex within 3 of the base, false for one beyond.</param>
    public HexCell Land(bool near) => Map.Hexes.Values
        .First(hex => hex.Role == HexRole.MemberLand && hex.Cell != Base && HexRange.IsWithin(Base, hex.Cell, 3) == near && LandMovement.CanOccupy(new MovementGround(Map, State.Infrastructure), hex.Cell)).Cell;

    /// <summary>Adds a unit of the other seat on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: An enemy to strike or fire at.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A fixture whose state holds the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="type">The unit type.</param>
    public OrderFixture WithEnemy(HexCell cell, UnitType type = UnitType.Infantry) =>
        this with { State = State with { Units = [.. State.Units, MercenaryFixture.Unit(State, Owner.Of(new SeatId(2)), State.Seats[1].Code, type, cell, 62)] } };

    /// <summary>Adds a unit of seat 1 on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: An own unit to give orders to.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The unit and the new fixture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="number">The unit number.</param>
    public (OrderFixture Fixture, MatchUnit Unit) WithOwn(HexCell cell, UnitType type, int number)
    {
        MatchUnit unit = MercenaryFixture.Unit(State, Owner.Of(One), State.Seats[0].Code, type, cell, number);
        return (this with { State = State with { Units = [.. State.Units, unit] } }, unit);
    }
}
