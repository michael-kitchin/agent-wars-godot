using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Works out the numbers that a unit must roll at or below to hit.</summary>
/// <remarks>
/// <para>Purpose: The attack number is the lesser of 17 and the greater of 2 and the printed number less weather and cover, plus the origin and tech bonuses. The defense number is the lesser of 17 and the printed number plus the two bonuses. Weather and cover never lower a defense.</para>
/// <para>When to use: By every rule that rolls a die.</para>
/// <para>Expected outcome: Pure numbers. A missile rolls nothing, so its numbers are 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HitNumbers
{
    /// <summary>Gives an attack number.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>attackHitThreshold</c>.</para>
    /// <para>When to use: When an attack is rolled.</para>
    /// <para>Expected outcome: A number from 2 to 17, or 0 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The attacker's type.</param>
    /// <param name="penalty">The weather penalty.</param>
    /// <param name="cover">The target's cover.</param>
    /// <param name="origin">The origin bonus.</param>
    /// <param name="tech">The tech attack bonus.</param>
    public static int Attack(UnitType type, int penalty, int cover, int origin, int tech)
    {
        if (!CombatValues.RollsInCombat(type))
        {
            return 0;
        }

        int reduced = Math.Max(CombatValues.MinAttack, CombatValues.Attack(type) - penalty - cover);
        return Math.Min(CombatValues.MaxHit, reduced + origin + tech);
    }

    /// <summary>Gives a defense number.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>defenseHitThreshold</c>.</para>
    /// <para>When to use: When a defender fires back.</para>
    /// <para>Expected outcome: A number up to 17, or 0 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The defender's type.</param>
    /// <param name="origin">The origin bonus.</param>
    /// <param name="tech">The tech defense bonus.</param>
    public static int Defense(UnitType type, int origin, int tech) =>
        CombatValues.RollsInCombat(type) ? Math.Min(CombatValues.MaxHit, CombatValues.Defense(type) + origin + tech) : 0;

    /// <summary>Gives the origin bonus of a unit standing in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: 2 at low and 4 at high, when the unit's area equals the hex's majority area: the country on the global map and an area ID on a regional map. The reference compared a regional unit's area ID with a country name, so the bonus never applied there. A null area never matches.</para>
    /// <para>When to use: With the hex where the unit stands when it rolls.</para>
    /// <para>Expected outcome: 0, 2 or 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="bonuses">The match's bonus levels.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="cell">The hex where it stands.</param>
    public static int OriginBonus(GameMap map, MatchBonuses bonuses, MatchUnit unit, HexCell cell)
    {
        GameLog.Trace("Origin bonus of {0} in {1}", unit.Id, cell);
        if (bonuses.Origin == BonusLevel.Off || unit.Origin.AreaId is not { } area)
        {
            return 0;
        }

        return map.MajorityAreas.TryGetValue(cell, out string? majority) && string.Equals(area, majority, StringComparison.Ordinal)
            ? (bonuses.Origin == BonusLevel.High ? 4 : 2)
            : 0;
    }

    /// <summary>Gives the cover of a strategic hex against a shooter.</summary>
    /// <remarks>
    /// <para>Purpose: Cover comes from the printed terrain kind, rugged flag and city flag of the hex. It has no match setting, so it always applies.</para>
    /// <para>When to use: When an attack on a hex is rolled.</para>
    /// <para>Expected outcome: 0 to 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The target hex.</param>
    /// <param name="shooter">Whether the shooter is an air unit or fires from the surface.</param>
    public static int Cover(GameMap map, HexCell cell, TerrainCoverShooter shooter)
    {
        if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return 0;
        }

        var place = new TerrainCoverPlace
        {
            TerrainKind = TerrainKindNames.Of(hex.Terrain),
            IsRugged = hex.Traits.IsRugged,
            IsCity = hex.Traits.IsCity,
        };
        return TerrainCoverRules.CoverFor(place, shooter);
    }
}
