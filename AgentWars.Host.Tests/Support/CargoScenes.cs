using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Host.Tests.Support;

/// <summary>Scenes with a ship and its passenger, for the tests of boarding.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests of every kind of seat the same harbor, ship and passenger.</para>
/// <para>When to use: As, or inside, the <c>prepare</c> function of a harness.</para>
/// <para>Expected outcome: The same hex and the same unit IDs on every call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CargoScenes
{
    /// <summary>Finds a coastal hex that touches the sea and land.</summary>
    /// <remarks>
    /// <para>Purpose: A harbor where a ship can be unloaded, and a land hex that its infantry can walk to.</para>
    /// <para>When to use: By the scenes of the cases.</para>
    /// <para>Expected outcome: The harbor and a land hex next to it, the same for every call.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has none.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    public static (HexCell Harbor, HexCell Land) Harbor(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        bool IsWater(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water;
        bool IsLand(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water;
        HexCell harbor = map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order()
            .First(cell => HexGrid.Disk(cell, 1).Any(IsWater) && HexGrid.Disk(cell, 1).Any(other => other != cell && IsLand(other)));
        return (harbor, HexGrid.Disk(harbor, 1).First(other => other != harbor && IsLand(other)));
    }

    /// <summary>Names the ship that the scene gives a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The scene and the cases agree on the unit without passing it around.</para>
    /// <para>When to use: By the scene and the cases.</para>
    /// <para>Expected outcome: An ID that the opening does not use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    public static UnitId ShipOf(MatchState state, int seat) => new(state.Seats[seat].Code, UnitType.Naval, 90 + seat);

    /// <summary>Names the infantry that the scene puts on or aboard a seat's ship.</summary>
    /// <remarks>
    /// <para>Purpose: The scene and the cases agree on the unit without passing it around.</para>
    /// <para>When to use: By the scene and the cases.</para>
    /// <para>Expected outcome: An ID that the opening does not use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    public static UnitId PassengerOf(MatchState state, int seat) => new(state.Seats[seat].Code, UnitType.Infantry, 80 + seat);

    /// <summary>Puts a ship with one passenger on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a seat a loaded ship that the opening does not have.</para>
    /// <para>When to use: As, or inside, the <c>prepare</c> function of a harness.</para>
    /// <para>Expected outcome: The state with the ship and its infantry on the hex, aboard unless it is told otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="aboard">Whether the infantry is already aboard.</param>
    public static MatchState WithLoadedShip(MatchState state, int seat, HexCell cell, bool aboard = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        MatchUnit home = state.Units.First(unit => unit.Owner == Owner.Of(state.Seats[seat].Id));
        var ship = new MatchUnit(ShipOf(state, seat), home.Owner, cell, home.Origin, 90 + seat);
        MatchUnit passenger = new MatchUnit(PassengerOf(state, seat), home.Owner, cell, home.Origin, 80 + seat) with { Carrier = aboard ? ship.Id : null };
        return state with { Units = [.. state.Units, ship, passenger] };
    }
}
