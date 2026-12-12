using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Movement;

/// <summary>The water and seaport rules for ships.</summary>
/// <remarks>
/// <para>Purpose: Decides which hexes a ship may stand on and which steps it may take. A hex is open when its kind is water or coastal, and a land seaport is any other hex with a seaport that still stands.</para>
/// <para>When to use: By the one-turn walk and by the route search.</para>
/// <para>Expected outcome: The same answers as the reference's naval strategic rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NavalMovement
{
    /// <summary>Tells whether a hex is open water or coast.</summary>
    /// <remarks>
    /// <para>Purpose: Open hexes are the ones that ships sail through.</para>
    /// <para>When to use: By the rules below and by the route search.</para>
    /// <para>Expected outcome: True when the hex is on the map and its kind is water or coastal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="cell">The strategic cell.</param>
    public static bool IsOpen(MovementGround ground, HexCell cell) =>
        ground.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain is TerrainKind.Water or TerrainKind.Coastal;

    /// <summary>Tells whether a hex is a land hex with a seaport.</summary>
    /// <remarks>
    /// <para>Purpose: A ship may stand in such a hex, but may not sail on through it.</para>
    /// <para>When to use: By the rules below and by the route search.</para>
    /// <para>Expected outcome: True when the hex is on the map, is not open and has a seaport that still stands.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="cell">The strategic cell.</param>
    public static bool IsLandSeaport(MovementGround ground, HexCell cell) =>
        ground.Map.Hexes.ContainsKey(cell) && !IsOpen(ground, cell) && ground.SeaportsOf(cell) > 0;

    /// <summary>Tells whether a ship may stand on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Open hexes and land seaports are the only places for a ship.</para>
    /// <para>When to use: To check a destination and an origin.</para>
    /// <para>Expected outcome: True when the hex is open or a land seaport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="cell">The strategic cell.</param>
    public static bool CanOccupy(MovementGround ground, HexCell cell) => IsOpen(ground, cell) || IsLandSeaport(ground, cell);

    /// <summary>Tells whether a ship may step between two neighboring hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A step needs both ends to be places for a ship and at least one of them open, so two land seaports are never linked.</para>
    /// <para>When to use: For each neighbor that a walk looks at.</para>
    /// <para>Expected outcome: True when the step is allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="from">The hex that the ship leaves.</param>
    /// <param name="to">The hex that it enters.</param>
    public static bool CanStep(MovementGround ground, HexCell from, HexCell to) =>
        CanOccupy(ground, from) && CanOccupy(ground, to) && (IsOpen(ground, from) || IsOpen(ground, to));
}
