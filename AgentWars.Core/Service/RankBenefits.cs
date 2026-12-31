using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>What a rank gives a unit.</summary>
/// <remarks>
/// <para>Purpose: The two benefits of rank, which hold only with step losses on. They take plain values, so that the client asks the same rules.</para>
/// <para>When to use: By weather attrition, repair and the unit tip.</para>
/// <para>Expected outcome: False, or the full price, whenever step losses are off.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class RankBenefits
{
    /// <summary>Says whether weather can never take a step from the unit.</summary>
    /// <param name="settings">The match's settings.</param>
    /// <param name="type">The unit's type.</param>
    /// <param name="record">The unit's record.</param>
    /// <returns>True for infantry and armor of rank Veteran or higher.</returns>
    public static bool IgnoresWeather(MatchSettings settings, UnitType type, ServiceRecord record)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(record);
        return settings.StepLosses && type is UnitType.Infantry or UnitType.Armor && ServiceRanks.Of(record.FightsUnderFire) >= Rank.Veteran;
    }

    /// <summary>Says whether the unit is repaired at half price.</summary>
    /// <param name="settings">The match's settings.</param>
    /// <param name="type">The unit's type.</param>
    /// <param name="record">The unit's record.</param>
    /// <returns>True for an Old Guard unit that is not a missile.</returns>
    public static bool HalvesRepair(MatchSettings settings, UnitType type, ServiceRecord record)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(record);
        return settings.StepLosses && type != UnitType.Missile && ServiceRanks.Of(record.FightsUnderFire) == Rank.OldGuard;
    }

    /// <summary>Says whether weather can take a step from any unit in this match.</summary>
    /// <param name="settings">The match's settings.</param>
    /// <returns>True with step losses on and the weather bonus not off.</returns>
    public static bool WeatherCanTakeSteps(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.StepLosses && settings.Bonuses.Weather != BonusLevel.Off;
    }

    /// <summary>Gives the price to repair one step of the unit.</summary>
    /// <param name="rules">The map's rules.</param>
    /// <param name="settings">The match's settings.</param>
    /// <param name="type">The unit's type.</param>
    /// <param name="record">The unit's record.</param>
    /// <returns>The full price, or half of it rounded up.</returns>
    public static int RepairPrice(MapRules rules, MatchSettings settings, UnitType type, ServiceRecord record)
    {
        ArgumentNullException.ThrowIfNull(rules);
        int price = StrengthPrices.RepairPrice(rules, settings, type);
        return HalvesRepair(settings, type, record) ? (price + 1) / 2 : price;
    }
}
