using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>The printed numbers of combat that do not depend on the match.</summary>
/// <remarks>
/// <para>Purpose: Keeps weapon ranges, attack and defense numbers and the casualty order in one place.</para>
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

    /// <summary>The number of sides of a combat die.</summary>
    /// <remarks>
    /// <para>Purpose: Rolls run from 1 to this number.</para>
    /// <para>When to use: By <see cref="CombatDice"/>.</para>
    /// <para>Expected outcome: 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DieSides = 20;

    /// <summary>The lowest number that an attack needs to hit.</summary>
    /// <remarks>
    /// <para>Purpose: Weather and cover cannot push an attack below it.</para>
    /// <para>When to use: By <see cref="HitNumbers"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinAttack = 2;

    /// <summary>The highest hit number of any roll.</summary>
    /// <remarks>
    /// <para>Purpose: Bonuses cannot lift a number past it.</para>
    /// <para>When to use: By <see cref="HitNumbers"/>.</para>
    /// <para>Expected outcome: 17.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxHit = 17;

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

    /// <summary>Gives the number that counter-fire must roll at or below against a strike on infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: 3 for a city, 7 for an airport and 3 for a seaport.</para>
    /// <para>When to use: After a strike on infrastructure.</para>
    /// <para>Expected outcome: 3 or 7. A strike on units has no counter-fire of this kind and gives 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The strike's target type.</param>
    public static int CounterFireThreshold(Orders.StrikeTarget target) => target switch
    {
        Orders.StrikeTarget.Urban => 3,
        Orders.StrikeTarget.Airport => 7,
        Orders.StrikeTarget.Seaport => 3,
        _ => 0,
    };

    /// <summary>Gives the printed attack number of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry 3, armor 10, naval 7, air 10 and missile 10 (only at launch).</para>
    /// <para>When to use: By <see cref="HitNumbers"/>.</para>
    /// <para>Expected outcome: A number from 3 to 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int Attack(UnitType type) => type switch
    {
        UnitType.Infantry => 3,
        UnitType.Naval => 7,
        _ => 10,
    };

    /// <summary>Gives the printed defense number of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry, armor and naval 7, air 3 and missile 0.</para>
    /// <para>When to use: By <see cref="HitNumbers"/> and the casualty order.</para>
    /// <para>Expected outcome: A number from 0 to 7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int Defense(UnitType type) => type switch
    {
        UnitType.Air => 3,
        UnitType.Missile => 0,
        _ => 7,
    };

    /// <summary>Tells whether a unit type rolls dice in a fight.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles never roll, they only hit when launched.</para>
    /// <para>When to use: By the fight rules.</para>
    /// <para>Expected outcome: False for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static bool RollsInCombat(UnitType type) => type != UnitType.Missile;

    /// <summary>Compares two unit types by the order that casualties are taken in.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles last, then the lowest defense first, then infantry, armor, naval, air. So an air unit dies first.</para>
    /// <para>When to use: To sort victims with a stable sort, so equal units keep the order they came in.</para>
    /// <para>Expected outcome: Negative when the left type is lost first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first type.</param>
    /// <param name="right">The second type.</param>
    public static int CompareCasualtyOrder(UnitType left, UnitType right)
    {
        int missile = (left == UnitType.Missile ? 1 : 0) - (right == UnitType.Missile ? 1 : 0);
        if (missile != 0)
        {
            return missile;
        }

        int defense = Defense(left) - Defense(right);
        return defense != 0 ? defense : PriorityIndex(left) - PriorityIndex(right);
    }

    /// <summary>Gives the place of a unit type in the tie-break of the casualty order.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry 0, armor 1, naval 2, air 3 and the rest 4.</para>
    /// <para>When to use: By <see cref="CompareCasualtyOrder"/>.</para>
    /// <para>Expected outcome: A number from 0 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    private static int PriorityIndex(UnitType type) => type switch
    {
        UnitType.Infantry => 0,
        UnitType.Armor => 1,
        UnitType.Naval => 2,
        UnitType.Air => 3,
        _ => 4,
    };
}
