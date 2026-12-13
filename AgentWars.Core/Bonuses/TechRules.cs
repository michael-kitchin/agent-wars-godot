using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Bonuses;

/// <summary>The tech bonus, for units born in highly urban hexes.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>techBonusRules.ts</c>: who counts as advanced, and the attack and defense bonuses.</para>
/// <para>When to use: By mercenary prices and fights.</para>
/// <para>Expected outcome: The rules read the printed urban count of the birth hex, never the current one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TechRules
{
    /// <summary>Tells whether a unit born in a hex is advanced.</summary>
    /// <remarks>
    /// <para>Purpose: A unit is advanced when its birth hex has at least the map's number of printed urban cells.</para>
    /// <para>When to use: When a price or a die threshold is found.</para>
    /// <para>Expected outcome: False for a unit without a birth hex or a birth hex that is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="birthCell">The unit's birth hex, or null.</param>
    public static bool IsAdvanced(GameMap map, HexCell? birthCell)
    {
        ArgumentNullException.ThrowIfNull(map);
        return birthCell is { } cell && map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Infrastructure.UrbanCells >= map.Profile.Rules.AdvancedMinUrbanCells;
    }

    /// <summary>Gives the attack bonus of an advanced unit.</summary>
    /// <remarks>
    /// <para>Purpose: An advanced unit hits 2 points easier at low and at high.</para>
    /// <para>When to use: When an attack's threshold is found.</para>
    /// <para>Expected outcome: 2 or 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="advanced">Whether the unit is advanced.</param>
    /// <param name="level">The tech bonus level.</param>
    public static int AttackBonus(bool advanced, BonusLevel level) => advanced && level != BonusLevel.Off ? 2 : 0;

    /// <summary>Gives the defense bonus of an advanced unit.</summary>
    /// <remarks>
    /// <para>Purpose: An advanced unit defends 2 points better at high only.</para>
    /// <para>When to use: When a defense's threshold is found.</para>
    /// <para>Expected outcome: 2 or 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="advanced">Whether the unit is advanced.</param>
    /// <param name="level">The tech bonus level.</param>
    public static int DefenseBonus(bool advanced, BonusLevel level) => advanced && level == BonusLevel.High ? 2 : 0;
}
