using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Builds small boards for the movement rule tests.</summary>
/// <remarks>
/// <para>Purpose: Gives each test a map of a few hexes with only the land mass, terrain, traits and seaports it needs.</para>
/// <para>When to use: Call <see cref="Create"/> with the hexes of a test, or <see cref="Land"/> for one hex.</para>
/// <para>Expected outcome: A board whose hexes are all on the map and have no tactical cells.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MovementBoard
{
    /// <summary>A strategic cell of resolution 3 in the middle of the board.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every test the same neighborhood.</para>
    /// <para>When to use: As the origin of a test.</para>
    /// <para>Expected outcome: A cell whose disks do not meet a pentagon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly HexCell Center = HexCell.Parse("83391afffffffff");

    /// <summary>Makes a board from hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the hexes in a map with the global profile at resolutions 3 and 6, and the infrastructure of the hexes in the movement ground.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A ground whose map holds exactly these hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes of the board.</param>
    public static MovementGround Create(IEnumerable<StrategicHex> hexes)
    {
        MapProfile profile = new("test_map", "Test Map", new MapResolutions(3, 6), MapCatalog.Global.Rules, MapCatalog.Global.Scaleranks, 4);
        GameMap map = new(
            profile,
            [],
            hexes.ToImmutableSortedDictionary(hex => hex.Cell, hex => hex),
            FrozenDictionary<HexCell, TacticalCell>.Empty,
            FrozenDictionary<HexCell, BirthCountry>.Empty,
            FrozenDictionary<HexCell, OriginArea>.Empty);
        return new MovementGround(map, ImmutableDictionary<HexCell, HexInfrastructure>.Empty);
    }

    /// <summary>Makes one land hex on continent 1.</summary>
    /// <remarks>
    /// <para>Purpose: Most tests need plain land with no water.</para>
    /// <para>When to use: To build the hexes of a test.</para>
    /// <para>Expected outcome: A plains hex with the traits and seaports given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The strategic cell.</param>
    /// <param name="traits">The movement traits.</param>
    /// <param name="seaports">The number of seaports.</param>
    public static StrategicHex Land(HexCell cell, HexTraits traits = default, int seaports = 0) =>
        new(cell, TerrainKind.Plains, HexRole.MemberLand, new LandMass(0, [1], []), new HexInfrastructure(0, 0, seaports)) { Traits = traits };

    /// <summary>Makes one hex of open water.</summary>
    /// <remarks>
    /// <para>Purpose: Ship tests need water next to land.</para>
    /// <para>When to use: To build the hexes of a test.</para>
    /// <para>Expected outcome: A water hex with no land mass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The strategic cell.</param>
    /// <param name="kind">Water or coastal.</param>
    public static StrategicHex Water(HexCell cell, TerrainKind kind = TerrainKind.Water) =>
        new(cell, kind, HexRole.Sea, new LandMass(100, [], []), default);
}
