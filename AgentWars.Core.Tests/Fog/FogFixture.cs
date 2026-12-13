using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Fog;

/// <summary>Shared setup of the fog tests.</summary>
/// <remarks>
/// <para>Purpose: Starts a match on a regional map and places units on chosen hexes, so each test can set up what it needs.</para>
/// <para>When to use: By the fog tests.</para>
/// <para>Expected outcome: Small states that the tests change with `with`.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FogFixture
{
    /// <summary>The map the fog tests play on.</summary>
    /// <remarks>
    /// <para>Purpose: One regional map keeps loading fast.</para>
    /// <para>When to use: By the fog tests.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static GameMap Map => RecordedStates.MapOf("northern_america");

    /// <summary>Starts a match.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a match with fog on and the seats given, each with the home chosen by the setup.</para>
    /// <para>When to use: By the fog tests.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kinds of the seats.</param>
    /// <param name="fog">Whether fog is on.</param>
    public static MatchState Start(SeatKind[] kinds, bool fog = true)
    {
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), fog);
        return MatchSetup.Create(Map, new NewMatchRequest(settings, [.. kinds.Select(kind => new SeatRequest(kind))], 12345), new SeededRandomSources());
    }

    /// <summary>Makes a unit of a seat on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a unit with a plain origin, so the test controls where it stands.</para>
    /// <para>When to use: By the fog tests.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that owns it.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="ordinal">The number among the units of this type that the seat has.</param>
    /// <param name="cell">The hex.</param>
    public static MatchUnit Unit(MatchSeat seat, UnitType type, int ordinal, HexCell cell) =>
        new(new UnitId(seat.Code, type, ordinal), Owner.Of(seat.Id), cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), ordinal);

    /// <summary>Makes a unit of Neutral on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral units have no seat, and fog treats them as another owner.</para>
    /// <para>When to use: By the fog tests.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">A seat whose side code the ID borrows.</param>
    /// <param name="ordinal">The number.</param>
    /// <param name="cell">The hex.</param>
    public static MatchUnit NeutralUnit(MatchSeat seat, int ordinal, HexCell cell) =>
        new(new UnitId(seat.Code, UnitType.Infantry, ordinal), Owner.Neutral, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), ordinal);

    /// <summary>Finds a hex with three rings of map around it.</summary>
    /// <remarks>
    /// <para>Purpose: A unit of any type can see its full range there.</para>
    /// <para>When to use: By the fog tests.</para>
    /// <para>Expected outcome: The first such hex in cell order, away from every home when possible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state whose homes to avoid.</param>
    public static HexCell Center(MatchState state)
    {
        HashSet<HexCell> homes = [.. state.Seats.SelectMany(seat => seat.Home.Hexes)];
        HexCell[] roomy = [.. Map.Hexes.Keys.Where(cell => HexGrid.Disk(cell, 3).All(Map.Hexes.ContainsKey))];
        return roomy.First(cell => HexGrid.Disk(cell, 3).All(near => !homes.Contains(near)));
    }

    /// <summary>Lists the hexes at an exact distance.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a hex that is off the disk of a unit by a known amount.</para>
    /// <para>When to use: By the fog tests.</para>
    /// <para>Expected outcome: The map hexes at the distance, in cell order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="center">The center.</param>
    /// <param name="distance">The distance.</param>
    public static HexCell[] Ring(HexCell center, int distance) =>
        [.. HexGrid.Disk(center, distance).Except(HexGrid.Disk(center, distance - 1)).Where(Map.Hexes.ContainsKey).Order()];

    /// <summary>Refreshes the intel of a state with nothing crossed.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the refresh as setup does.</para>
    /// <para>When to use: By the fog tests.</para>
    /// <para>Expected outcome: The refreshed state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public static MatchState Refresh(MatchState state) => IntelRefresh.Apply(Map, state, new Dictionary<Owner, ImmutableSortedSet<HexCell>>());
}
