using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>The printed numbers of combat that do not depend on the match.</summary>
/// <remarks>
/// <para>Purpose: Keeps weapon ranges and hit values in one place.</para>
/// <para>When to use: By the order checks and the fight rules.</para>
/// <para>Expected outcome: Pure lookups.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CombatValues
{
    /// <summary>The hexes that an air unit may strike or drop at.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's air strike range.</para>
    /// <para>When to use: By strike and drop checks.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AirStrikeRange = 3;

    /// <summary>Gives the weapon range of a unit type in hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry 0, armor 1, naval 2, air 3 and missile 0, as in the reference.</para>
    /// <para>When to use: When a ranged attack is checked or resolved.</para>
    /// <para>Expected outcome: 0 means the unit has no ranged attack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int WeaponRange(UnitType type) => type switch
    {
        UnitType.Armor => 1,
        UnitType.Naval => 2,
        UnitType.Air => AirStrikeRange,
        _ => 0,
    };
}
