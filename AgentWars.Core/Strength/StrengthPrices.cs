using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>How the step losses option changes prices.</summary>
/// <remarks>
/// <para>Purpose: A unit that takes more hits costs more. The percents and the raise capacity multipliers live here only, and the build and hire rules read them.</para>
/// <para>When to use: Through <see cref="Production.BuildRules"/> and <see cref="Mercenaries.MercenaryPrices"/>.</para>
/// <para>Expected outcome: With the option off every price is the one in the map's rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrengthPrices
{
    /// <summary>The percent of a map's cost that a unit costs with step losses on.</summary>
    /// <remarks>
    /// <para>Purpose: Prices each type for the hits it takes.</para>
    /// <para>When to use: By <see cref="Adjusted"/> and by rules texts.</para>
    /// <para>Expected outcome: 150 for infantry, naval and air, 200 for armor and 100 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int CostPercent(UnitType type) => type switch
    {
        UnitType.Armor => 200,
        UnitType.Missile => 100,
        _ => 150,
    };

    /// <summary>The cost of a unit in a match.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the percent with integer math, halves rounded up.</para>
    /// <para>When to use: On a cost read from a map's rules.</para>
    /// <para>Expected outcome: The cost unchanged with the option off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="cost">The cost in the map's rules.</param>
    public static int Adjusted(MatchSettings settings, UnitType type, int cost)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.StepLosses ? ((cost * CostPercent(type)) + 50) / 100 : cost;
    }

    /// <summary>How many times its city cells a hex can raise in mercenaries in a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps about as many units raisable when units cost more.</para>
    /// <para>When to use: By <see cref="Mercenaries.MercenaryPrices.RaiseCapacity"/>.</para>
    /// <para>Expected outcome: 3 with step losses on and 2 with it off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    public static int RaiseCapacityMultiplier(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.StepLosses ? 3 : 2;
    }

    /// <summary>The price of repairing one step of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: A step costs the unit's cost in this match divided by its hits, halves rounded up.</para>
    /// <para>When to use: By repair, and by texts that quote the price.</para>
    /// <para>Expected outcome: 15, 27, 50 and 45 for infantry, armor, naval and air on the global map.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a unit type.</para>
    /// </remarks>
    /// <param name="rules">The rules of the map.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    public static int RepairPrice(MapRules rules, MatchSettings settings, UnitType type)
    {
        int cost = BuildRules.UnitCost(rules, settings, type);
        int hits = UnitStrength.MaxHits(settings, type);
        return ((2 * cost) + hits) / (2 * hits);
    }
}
