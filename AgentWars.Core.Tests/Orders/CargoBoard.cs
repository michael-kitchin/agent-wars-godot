using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>A small map and state for the tests of cargo edits and boarding.</summary>
/// <remarks>
/// <para>Purpose: Gives every transport test the same hexes: a coast, a water seaport that seat 1 controls, open water, a land seaport with sea access, a land seaport without it, plain inland and wetland.</para>
/// <para>When to use: By the tests of slot edits, boarding orders and going ashore. The seats are those of <see cref="OrderBoard"/>: seat 1 human, seat 2 AI, seat 3 human.</para>
/// <para>Expected outcome: One fixed map, and states with the units that a test names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CargoBoard
{
    /// <summary>The ring around the coast, in a fixed order.</summary>
    /// <remarks>
    /// <para>Purpose: Names the six neighbors once.</para>
    /// <para>When to use: By the hex fields below.</para>
    /// <para>Expected outcome: Six cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell[] Ring = [.. HexGrid.Disk(MovementBoard.Center, 1).Where(cell => cell != MovementBoard.Center)];

    /// <summary>A coastal hex, where ships always load and unload.</summary>
    /// <remarks>
    /// <para>Purpose: The ordinary harbor of the tests.</para>
    /// <para>When to use: As the hex of a ship and its cargo.</para>
    /// <para>Expected outcome: The center of the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell Coast => MovementBoard.Center;

    /// <summary>A water hex with a seaport that seat 1 controls.</summary>
    /// <remarks>
    /// <para>Purpose: Loading works here for seat 1 only.</para>
    /// <para>When to use: In tests of controlled water seaports.</para>
    /// <para>Expected outcome: A neighbor of the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell WaterPort => Ring[0];

    /// <summary>A water hex with no seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Open sea, where nothing loads or unloads.</para>
    /// <para>When to use: In tests of ships at sea.</para>
    /// <para>Expected outcome: A neighbor of the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell OpenWater => Ring[1];

    /// <summary>A land hex with a seaport and sea access.</summary>
    /// <remarks>
    /// <para>Purpose: Loading and unloading work here for every owner.</para>
    /// <para>When to use: In tests of land seaports.</para>
    /// <para>Expected outcome: A neighbor of the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell LandPort => Ring[2];

    /// <summary>A land hex with a seaport and no sea access.</summary>
    /// <remarks>
    /// <para>Purpose: Unloading works here, loading does not.</para>
    /// <para>When to use: In tests of landings.</para>
    /// <para>Expected outcome: A neighbor of the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell DryPort => Ring[3];

    /// <summary>A land hex with no seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Neither loading nor landing from the sea works here.</para>
    /// <para>When to use: In tests of refusals on land.</para>
    /// <para>Expected outcome: A neighbor of the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell Inland => Ring[4];

    /// <summary>A wetland hex.</summary>
    /// <remarks>
    /// <para>Purpose: Unloading works here without a port.</para>
    /// <para>When to use: In tests of landings.</para>
    /// <para>Expected outcome: A neighbor of the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell Wetland => Ring[5];

    /// <summary>Builds the map.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the hexes above, with a ring of water around them.</para>
    /// <para>When to use: In every transport test.</para>
    /// <para>Expected outcome: A map of the coast, its six neighbors and the water outside them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static GameMap Map()
    {
        StrategicHex Land(HexCell cell, TerrainKind terrain, bool seaAccess = false) =>
            new(cell, terrain, HexRole.MemberLand, new LandMass(0, [1], []), default) { HasSeaAccess = seaAccess };
        IEnumerable<StrategicHex> water = HexGrid.Disk(MovementBoard.Center, 3).Except(HexGrid.Disk(MovementBoard.Center, 1)).Select(cell => MovementBoard.Water(cell));
        StrategicHex[] near =
        [
            Land(Coast, TerrainKind.Coastal),
            MovementBoard.Water(WaterPort),
            MovementBoard.Water(OpenWater),
            Land(LandPort, TerrainKind.Plains, true),
            Land(DryPort, TerrainKind.Plains),
            Land(Inland, TerrainKind.Plains),
            Land(Wetland, TerrainKind.Wetlands),
        ];
        return MovementBoard.Create(near.Concat(water)).Map;
    }

    /// <summary>Builds a state with the units that a test names.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the seaports and the control of the water port to the standard test state.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A planning state where the water port, the land port and the dry port each have one seaport, and seat 1 controls the water port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">Each unit's seat number, type, ordinal and hex.</param>
    public static MatchState State(params (int Seat, UnitType Type, int Ordinal, HexCell Cell)[] units)
    {
        MatchState state = OrderBoard.With(false, units);
        return state with
        {
            Infrastructure = state.Infrastructure.SetItem(WaterPort, new HexInfrastructure(0, 0, 1)).SetItem(LandPort, new HexInfrastructure(0, 0, 1)).SetItem(DryPort, new HexInfrastructure(0, 0, 1)),
            Control = state.Control.SetItem(WaterPort, Owner.Of(state.Seats[0].Id)),
        };
    }

    /// <summary>Finds the ID of a unit that a test placed.</summary>
    /// <remarks>
    /// <para>Purpose: Spares each test the seat's side code.</para>
    /// <para>When to use: After <see cref="State"/>.</para>
    /// <para>Expected outcome: The unit's ID.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no such unit exists.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat number from 1.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="ordinal">The unit's number.</param>
    public static UnitId Id(MatchState state, int seat, UnitType type, int ordinal) =>
        state.Units.First(unit => unit.Id.Side == state.Seats[seat - 1].Code && unit.Type == type && unit.Id.Ordinal == ordinal).Id;
}
