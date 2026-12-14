using AgentWars.Core.Maps;

namespace AgentWars.Core.Tests.Recordings.Support;

/// <summary>Makes small recorded snapshots on a real map, for the recording tests.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests a snapshot with the same members as the Electron game's, as plain dictionaries, so a test can damage a member by changing it. It uses only public members of the core, so the presentation tests can link it.</para>
/// <para>When to use: By the tests that build recordings with <see cref="RecordingBuilder"/>.</para>
/// <para>Expected outcome: A snapshot of three seats, a human and two AI seats, each with a unit on its first home hex, a ship that carries a unit, the homes as territory, one damaged hex and one fortified hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SnapshotFactory
{
    /// <summary>Makes the snapshot of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The base that tests change.</para>
    /// <para>When to use: For each turn that a test records.</para>
    /// <para>Expected outcome: A dictionary that serializes like the Electron game's snapshot, with the members of the plan's table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, which needs at least three homes.</param>
    /// <param name="turn">The turn number.</param>
    public static Dictionary<string, object?> Create(GameMap map, int turn)
    {
        ArgumentNullException.ThrowIfNull(map);
        string[] ids = ["human", "opponent", "opponent2"];
        string[] units = ["h1-i1", "a1-i1", "a2-i1"];
        var seats = new List<object>();
        var unitRows = new List<object>();
        var control = new List<object>();
        var infrastructure = new List<object>();
        for (int index = 0; index < ids.Length; index++)
        {
            HomeRegion home = map.Homes[index];
            seats.Add(new Dictionary<string, object?>
            {
                ["seatId"] = ids[index],
                ["seatOrder"] = index + 1,
                ["kind"] = index == 0 ? "human" : "ai",
                ["homeRegion"] = index == 1 ? home.DisplayName : home.Id,
                ["nickname"] = index == 0 ? "Player" : null,
                ["outTurn"] = null,
                ["outBy"] = null,
                ["outReasons"] = new List<string>(),
                ["place"] = null,
            });
            unitRows.Add(Unit(units[index], ids[index], home.Hexes[0].ToString(), index + 1, "US-TX"));
            foreach (var cell in home.Hexes)
            {
                control.Add(new Dictionary<string, object?> { ["h3Index"] = cell.ToString(), ["controllerPlayerId"] = ids[index] });
                HexInfrastructure printed = map.Hexes[cell].Infrastructure;
                bool damaged = cell == home.Hexes[1];
                infrastructure.Add(new Dictionary<string, object?>
                {
                    ["h3Index"] = cell.ToString(),
                    ["urbanHexCount"] = damaged && printed.UrbanCells > 0 ? printed.UrbanCells - 1 : printed.UrbanCells,
                    ["airportCount"] = printed.Airports,
                    ["seaportCount"] = printed.Seaports,
                    ["fortifiedCount"] = cell == home.Hexes[0] ? 2 : 0,
                });
            }
        }

        unitRows.Add(Unit("a1-n1", "opponent", map.Homes[1].Hexes[0].ToString(), 5, "CA"));
        Dictionary<string, object?> cargo = Unit("a1-i2", "opponent", map.Homes[1].Hexes[0].ToString(), 6, "not a code");
        cargo["embarkedOnCarrierUnitId"] = "a1-n1";
        unitRows.Add(cargo);
        return new Dictionary<string, object?>
        {
            ["turnNumber"] = turn,
            ["phase"] = "planning",
            ["gameSize"] = "medium",
            ["victory"] = new Dictionary<string, object?> { ["rule"] = "last_side_standing", ["turnLimit"] = null },
            ["fogOfWarEnabled"] = false,
            ["gameMap"] = new Dictionary<string, object?> { ["id"] = map.Profile.Id, ["displayName"] = "Free text that must never be read" },
            ["startMonth"] = 3,
            ["originBonusEnabled"] = true,
            ["originBonusLevel"] = "low",
            ["terrainBonusEnabled"] = true,
            ["terrainBonusLevel"] = "high",
            ["weatherBonusEnabled"] = false,
            ["weatherBonusLevel"] = "low",
            ["techBonusEnabled"] = true,
            ["techBonusLevel"] = "low",
            ["seats"] = seats,
            ["units"] = unitRows,
            ["strategicControl"] = control,
            ["strategicInfrastructure"] = infrastructure,
        };
    }

    /// <summary>Makes one unit row.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the snapshot code.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A unit with an origin whose country code is the given text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit ID.</param>
    /// <param name="player">The owner text.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="order">The display number.</param>
    /// <param name="country">The country code.</param>
    private static Dictionary<string, object?> Unit(string id, string player, string cell, int order, string country) => new()
    {
        ["id"] = id,
        ["player"] = player,
        ["unitType"] = "infantry",
        ["h3Index"] = cell,
        ["displayOrder"] = order,
        ["origin"] = new Dictionary<string, object?> { ["birthSubdivisionCode"] = null, ["birthCountryCode"] = country, ["birthCountryName"] = "Never read" },
    };
}
