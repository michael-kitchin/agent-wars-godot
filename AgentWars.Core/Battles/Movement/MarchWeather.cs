using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The weather of a battle as the march rules read it.</summary>
/// <remarks>
/// <para>Purpose: Holds the reference's <c>weatherEnabled</c>, <c>weather</c> and <c>weatherTags</c> arguments, which every land step cost takes together.</para>
/// <para>When to use: Pass <see cref="None"/> when weather is off, or build one from the battle and the moving sub-unit.</para>
/// <para>Expected outcome: With the flag off, no weather changes any price.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Enabled">Whether the weather bonus is on.</param>
/// <param name="State">The battle's weather, or null.</param>
/// <param name="Tags">The weather the mover is used to.</param>
public sealed record MarchWeather(bool Enabled, WeatherState? State, ImmutableArray<WeatherState> Tags)
{
    /// <summary>Gets a weather that changes no price.</summary>
    /// <remarks>
    /// <para>Purpose: The default when a caller passes no weather.</para>
    /// <para>When to use: When the weather bonus is off, and in tests.</para>
    /// <para>Expected outcome: Disabled, with no state and no tags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MarchWeather None { get; } = new(false, null, []);

    /// <summary>Builds the weather of a battle for one mover.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the battle's frozen weather and the mover's tags.</para>
    /// <para>When to use: When a march is checked or planned for a sub-unit.</para>
    /// <para>Expected outcome: Enabled when the battle's weather level is not off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="tags">The mover's weather tags.</param>
    public static MarchWeather Of(Battle battle, ImmutableArray<WeatherState> tags)
    {
        ArgumentNullException.ThrowIfNull(battle);
        return new MarchWeather(battle.WeatherLevel != BonusLevel.Off, battle.Weather, tags.IsDefault ? [] : tags);
    }

    /// <summary>Gives a land unit's enter cost for one open-ground step after weather.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalWeatherOpenGroundCost</c>: snow and rain make open ground cost at least 2 for infantry that is not used to that weather.</para>
    /// <para>When to use: Only for a step priced by raw terrain, not a road, urban or rubble step.</para>
    /// <para>Expected outcome: The base cost unless the weather applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="category">The destination's category.</param>
    /// <param name="baseCost">The cost without weather.</param>
    public double OpenGroundCost(UnitType type, TacticalMovementCategory category, double baseCost)
    {
        if (!Enabled || type != UnitType.Infantry || State is not { } weather || weather is not (WeatherState.Snow or WeatherState.Rain) || Tags.Contains(weather))
        {
            return baseCost;
        }

        bool open = category is TacticalMovementCategory.Plains or TacticalMovementCategory.Desert or TacticalMovementCategory.Wetlands or TacticalMovementCategory.Arctic or TacticalMovementCategory.Coastal;
        return open ? Math.Max(baseCost, 2) : baseCost;
    }
}
