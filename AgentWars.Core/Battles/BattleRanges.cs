using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>The movement budgets, ranged attack ranges and sub-unit counts of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalRanges.ts</c> and <c>tacticalSubUnitCounts.ts</c>. These numbers are the baseline before terrain changes them, and a strategic unit becomes a fixed number of sub-units.</para>
/// <para>When to use: By the march planner, the order checks, placement and the choice of an AI-only battle.</para>
/// <para>Expected outcome: Pure lookups.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRanges
{
    /// <summary>The cells between a ferry's start and its landing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>AIR_FERRY_RANGE_HEXES</c>.</para>
    /// <para>When to use: By the ferry checks of a battle.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AirFerryRange = 4;

    /// <summary>Gives the baseline movement points of a unit type for one beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>MOVEMENT_RANGE_BY_UNIT_TYPE</c>. Terrain may reduce the budget, and air does not use the march system.</para>
    /// <para>When to use: When a march is checked or planned.</para>
    /// <para>Expected outcome: Infantry 2, armor 4, naval 3, air 0 and missile 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int Movement(UnitType type)
    {
        GameLog.Trace("Reading the battle movement of {0}", type);
        return type switch
        {
            UnitType.Infantry => 2,
            UnitType.Armor => 4,
            UnitType.Naval => 3,
            _ => 0,
        };
    }

    /// <summary>Gives the baseline ranged attack range of a unit type, in cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>RANGED_RANGE_BY_UNIT_TYPE</c>, before terrain caps it. Air may strike anywhere in the area.</para>
    /// <para>When to use: When a ranged target is checked.</para>
    /// <para>Expected outcome: Infantry 2, armor 5, naval 10, air 99 and missile 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int Ranged(UnitType type)
    {
        GameLog.Trace("Reading the battle ranged range of {0}", type);
        return type switch
        {
            UnitType.Infantry => 2,
            UnitType.Armor => 5,
            UnitType.Naval => 10,
            UnitType.Air => 99,
            _ => 0,
        };
    }

    /// <summary>Tells whether a unit type has a ranged attack in a battle at all.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>unitHasTacticalRangedBaseline</c>.</para>
    /// <para>When to use: Where a selection gate asks whether the type can use ranged fire.</para>
    /// <para>Expected outcome: True for infantry, armor, naval and air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static bool HasRangedBaseline(UnitType type) => Ranged(type) >= 1;

    /// <summary>Gives the number of sub-units that a strategic unit becomes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalSubUnitCountForStrategicUnitType</c>.</para>
    /// <para>When to use: By placement and by the owner sum.</para>
    /// <para>Expected outcome: Infantry 8, armor 4, air 3, naval 4 and missile 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int SubUnitCount(UnitType type)
    {
        GameLog.Trace("Reading the sub-unit count of {0}", type);
        return type switch
        {
            UnitType.Infantry => 8,
            UnitType.Armor => 4,
            UnitType.Air => 3,
            UnitType.Naval => 4,
            UnitType.Missile => 1,
            _ => 0,
        };
    }

    /// <summary>Adds up the sub-units of the units of one owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalSubUnitCountForOwner</c>. A choice between AI-only battles compares sides by these counts.</para>
    /// <para>When to use: Once for each owner on a contested hex, with the units already on that hex.</para>
    /// <para>Expected outcome: The sum for the units that the owner holds, and nothing for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match, which make a damaged unit bring fewer.</param>
    /// <param name="units">The units on the hex.</param>
    /// <param name="owner">The owner to add up.</param>
    public static int SubUnitCountForOwner(MatchSettings settings, IEnumerable<MatchUnit> units, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(units);
        GameLog.Trace("Adding up the sub-units of {0}", owner);
        return units.Where(unit => unit.Owner == owner).Sum(unit => BattleStrength.SubUnits(settings, unit));
    }

    /// <summary>Words the refusal of a target that is too far.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatTargetOutOfRangeReason</c>, which a model reads.</para>
    /// <para>When to use: When a ranged order has a target beyond the range.</para>
    /// <para>Expected outcome: Text such as <c>Target out of range (infantry range 2)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="range">The range that applied.</param>
    public static string TargetOutOfRange(UnitType type, int range) =>
        string.Create(CultureInfo.InvariantCulture, $"Target out of range ({type.ToString().ToLowerInvariant()} range {range})");

    /// <summary>Words the refusal of a ferry destination that is too far.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatFerryOutOfRangeReason</c>.</para>
    /// <para>When to use: When a ferry order has a destination beyond the range.</para>
    /// <para>Expected outcome: Text such as <c>Destination out of ferry range (4)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="range">The range that applied.</param>
    public static string FerryOutOfRange(int range) =>
        string.Create(CultureInfo.InvariantCulture, $"Destination out of ferry range ({range})");
}
