using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>A small match with a human seat and an AI seat, and a battle on one of its hexes.</summary>
/// <remarks>
/// <para>Purpose: Gives the order check tests a real map, real seats and real battle cells without a reference snapshot.</para>
/// <para>When to use: In tests of the checks of a beat.</para>
/// <para>Expected outcome: A value. The battle starts with no sub-units, and tests add the ones they need.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The loaded map.</param>
/// <param name="State">The match state.</param>
/// <param name="Human">The human seat's owner.</param>
/// <param name="Ai">The AI seat's owner.</param>
/// <param name="Hex">The hex of the battle.</param>
internal sealed record BattleWorld(GameMap Map, MatchState State, Owner Human, Owner Ai, HexCell Hex)
{
    /// <summary>Starts the world on the Caribbean map.</summary>
    /// <remarks>
    /// <para>Purpose: A small map that loads quickly.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: Seat 1 is human, seat 2 an AI, and the battle hex is the first hex of seat 1's home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static BattleWorld Start()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        return new BattleWorld(map, state, Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), state.Seats[0].Home.Hexes[0]);
    }

    /// <summary>Gets the cells of the battle's area.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests pick cells that are really in the battle.</para>
    /// <para>When to use: When a test places a sub-unit.</para>
    /// <para>Expected outcome: The area's cells in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Cells => BattleArea.For(Map, Hex).Cells;

    /// <summary>Gets the core cells of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests pick a core cell and a margin cell.</para>
    /// <para>When to use: When a test needs one or the other.</para>
    /// <para>Expected outcome: The core cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Core => BattleArea.For(Map, Hex).Core;

    /// <summary>Makes a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: When a test needs a sub-unit.</para>
    /// <para>Expected outcome: A sub-unit of a made-up parent, with the given slot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="slot">The slot, which also names the parent.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="carrier">The carrier it is aboard, or null.</param>
    public static SubUnit Sub(Owner owner, UnitType type, int slot, HexCell cell, SubUnitId? carrier = null) =>
        new(Id(type, slot), owner, type, cell) { EmbarkedOn = carrier };

    /// <summary>Makes the id of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test name a carrier before it exists.</para>
    /// <para>When to use: When a test needs an id.</para>
    /// <para>Expected outcome: The id of slot 1 of a made-up parent of the type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="number">The number of the parent.</param>
    public static SubUnitId Id(UnitType type, int number) =>
        new(new UnitId(new SideCode(SeatKind.Human, 1), type, number), 1);

    /// <summary>Gives the context of a battle with the sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the battle and the context that the checks read.</para>
    /// <para>When to use: In the test body.</para>
    /// <para>Expected outcome: A context of a battle between the human and the AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The sub-units.</param>
    public BattleContext With(params SubUnit[] units) =>
        BattleContext.Of(Map, State with { Infrastructure = State.Infrastructure.SetItem(Hex, new HexInfrastructure(1, 1, 1)) }, new Battle(BattleId.For(Hex, 1, 1), Hex, 1, new BattleParties(Human, Ai, BattleShape.WithHuman), [.. units]));

    /// <summary>Gives a core cell that has the whole disk of three rings around it inside the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test lay out units around a center.</para>
    /// <para>When to use: When a test needs room around a cell.</para>
    /// <para>Expected outcome: The middle core cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell Center => Core[Core.Length / 2];

    /// <summary>Gives the context of a battle whose cells around a center are all of one kind.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>coastalFootprintTerrain</c> and plains footprints.</para>
    /// <para>When to use: When a test needs a known terrain.</para>
    /// <para>Expected outcome: A context whose terrain is of the kind in the disk around the center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of every cell in the disk and of the enclosing hex.</param>
    /// <param name="rings">The radius of the disk in rings.</param>
    /// <param name="units">The sub-units.</param>
    public BattleContext On(AgentWars.Core.Terrain.TerrainKind kind, int rings, params SubUnit[] units) =>
        With(units) with { Terrain = AgentWars.Core.Tests.Battles.Movement.PlannerFixtures.Ground(kind, HexGrid.Disk(Center, rings).Select(cell => (cell, kind))) };
}
