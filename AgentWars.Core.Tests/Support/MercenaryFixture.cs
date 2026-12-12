using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds small matches for the mercenary tests.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests a match on the Caribbean map with chosen seats and an open hex that no home owns.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Matches that start as MatchSetup makes them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MercenaryFixture
{
    /// <summary>Starts a match on the Caribbean map.</summary>
    /// <remarks>
    /// <para>Purpose: Seats of the given kinds, fog as asked.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The map and the opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (GameMap Map, MatchState State) Start(bool fog, params SeatKind[] kinds) => StartOn("caribbean", fog, kinds);

    /// <summary>Starts a match on a chosen map.</summary>
    /// <remarks>
    /// <para>Purpose: Matches of five or six seats need a larger map than the Caribbean.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The map and the opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (GameMap Map, MatchState State) StartOn(string mapId, bool fog, params SeatKind[] kinds)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), fog), [.. kinds.Select(kind => new SeatRequest(kind))], 12345);
        return (map, MatchSetup.Create(map, request, new SeededRandomSources()));
    }

    /// <summary>Finds a land hex that no home owns.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a hex that every seat may raise in, once it has cities.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HexCell OpenHex(GameMap map, MatchState state) =>
        map.Hexes.Values.First(hex => hex.Role == HexRole.MemberLand && !state.Seats.Any(seat => seat.Home.Hexes.Contains(hex.Cell)) && !state.Control.ContainsKey(hex.Cell)).Cell;

    /// <summary>Makes a unit of a seat or of Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Builds units the opening state does not hold.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A unit with the next free number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchUnit Unit(MatchState state, Owner owner, SideCode side, UnitType type, HexCell cell, int number, bool mercenary = false) =>
        new(new UnitId(side, type, number), owner, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), number) { IsMercenary = mercenary };

    /// <summary>Gives a seat credits.</summary>
    /// <remarks>
    /// <para>Purpose: Funds the hire tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The state with the credits set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState WithCredits(MatchState state, SeatId seat, int credits) => state.WithSeat(seat, own => own with { Credits = credits });
}
