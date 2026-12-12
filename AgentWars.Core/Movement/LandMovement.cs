using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Movement;

/// <summary>The land mass rules for infantry and armor.</summary>
/// <remarks>
/// <para>Purpose: Decides which hexes a land unit may stand on and which steps it may take. Terrain kind plays no part.</para>
/// <para>When to use: By the one-turn walk and by the route search.</para>
/// <para>Expected outcome: The same answers as the reference's land mass rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LandMovement
{
    /// <summary>Tells whether a land unit may stand on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex needs a continent or an island.</para>
    /// <para>When to use: To check a destination.</para>
    /// <para>Expected outcome: True when the hex is on the map and has a continent or an island.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="cell">The strategic cell.</param>
    public static bool CanOccupy(MovementGround ground, HexCell cell) =>
        ground.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && (!hex.LandMass.ContinentIds.IsEmpty || !hex.LandMass.IslandIds.IsEmpty);

    /// <summary>Tells whether a land unit may step between two neighboring hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A step needs a shared continent ID or island ID and a destination with less than 85 percent water. The origin's water share does not matter.</para>
    /// <para>When to use: For each neighbor that a walk looks at.</para>
    /// <para>Expected outcome: True when the step is allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The board.</param>
    /// <param name="from">The hex that the unit leaves.</param>
    /// <param name="to">The hex that it enters.</param>
    public static bool CanStep(MovementGround ground, HexCell from, HexCell to)
    {
        if (!ground.Map.Hexes.TryGetValue(from, out StrategicHex? origin) || !ground.Map.Hexes.TryGetValue(to, out StrategicHex? target))
        {
            return false;
        }

        return target.LandMass.WaterPercent < GameMapLoader.LandMaxWaterPercent
            && (origin.LandMass.ContinentIds.Intersect(target.LandMass.ContinentIds).Any() || origin.LandMass.IslandIds.Intersect(target.LandMass.IslandIds).Any());
    }
}
