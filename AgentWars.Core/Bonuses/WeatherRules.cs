using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Units;

namespace AgentWars.Core.Bonuses;

/// <summary>The weather bonus, which slows units and weakens their attacks.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>weatherBonusRules.ts</c> for strategic play: the month's state, acclimation tags, slowed movement, attack penalties and the ferry hop range.</para>
/// <para>When to use: By movement, fights and air orders.</para>
/// <para>Expected outcome: Every rule answers "no effect" when the weather level is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WeatherRules
{
    /// <summary>The months of one state that give a unit its tag.</summary>
    /// <remarks>
    /// <para>Purpose: A unit born where a state lasts three months or more is used to it.</para>
    /// <para>When to use: By <see cref="TagsFor"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int AcclimationMonths = 3;

    /// <summary>The most tags a unit may have.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps only the strongest two states of the birth hex.</para>
    /// <para>When to use: By <see cref="TagsFor"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxTags = 2;

    /// <summary>Finds the weather of a hex on a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the month of the turn from the hex's year.</para>
    /// <para>When to use: Before a move, a ferry or an attack that the weather may change.</para>
    /// <para>Expected outcome: The month's display state, or mild for a hex without a record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The strategic hex.</param>
    /// <param name="turn">The turn number.</param>
    /// <param name="startMonth">The month of turn 1.</param>
    public static WeatherState StateAt(GameMap map, HexCell cell, int turn, int startMonth)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!map.Weather.TryGetValue(cell, out ImmutableArray<WeatherMonth> year))
        {
            return WeatherState.Mild;
        }

        return year[GameCalendar.DateFor(map.Profile.Id, turn, startMonth).MonthIndex].Display;
    }

    /// <summary>Finds the acclimation tags of a unit born in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Counts snow and rain months by their display and heat months by the heat flag, keeps the states with three months or more, takes the two with the most, and lists them as snow, rain, heat.</para>
    /// <para>When to use: Once for each unit that an attack or a move checks.</para>
    /// <para>Expected outcome: No tags for a unit without a birth hex or a hex without a record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="birthCell">The unit's birth hex, or null.</param>
    public static ImmutableArray<WeatherState> TagsFor(GameMap map, HexCell? birthCell)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (birthCell is not { } cell || !map.Weather.TryGetValue(cell, out ImmutableArray<WeatherMonth> year))
        {
            return [];
        }

        int snow = year.Count(month => month.Display == WeatherState.Snow);
        int rain = year.Count(month => month.Display == WeatherState.Rain);
        int heat = year.Count(month => month.CountsAsHeat);
        (WeatherState State, int Count)[] ties = [(WeatherState.Snow, snow), (WeatherState.Heat, heat), (WeatherState.Rain, rain)];
        HashSet<WeatherState> kept = [.. ties.Where(entry => entry.Count >= AcclimationMonths).OrderByDescending(entry => entry.Count).Take(MaxTags).Select(entry => entry.State)];
        return [.. new[] { WeatherState.Snow, WeatherState.Rain, WeatherState.Heat }.Where(kept.Contains)];
    }

    /// <summary>Tells whether the weather slows a unit's strategic move to one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Low slows armor in snow or rain and naval units in snow. High adds armor in heat and naval units in rain. A tag for the state exempts the unit.</para>
    /// <para>When to use: When the range of a move or route is found.</para>
    /// <para>Expected outcome: True when the unit is slowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="weather">The weather at the unit's hex.</param>
    /// <param name="tags">The unit's tags.</param>
    /// <param name="level">The weather bonus level.</param>
    public static bool Slows(UnitType type, WeatherState weather, ImmutableArray<WeatherState> tags, BonusLevel level)
    {
        if (level == BonusLevel.Off || weather == WeatherState.Mild || tags.Contains(weather))
        {
            return false;
        }

        return SlowingStates(type, level).Contains(weather);
    }

    /// <summary>Lists the weather states that slow a unit type, in the order the prompts name them.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the table of slowing states in one place, for the movement check and for the rules text.</para>
    /// <para>When to use: By <see cref="Slows"/> and by the weather rule of the prompt.</para>
    /// <para>Expected outcome: Armor at low snow and rain, plus heat at high. Naval at low snow, plus rain at high. Nothing for other types or when the level is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="level">The weather bonus level.</param>
    public static ImmutableArray<WeatherState> SlowingStates(UnitType type, BonusLevel level) => (type, level) switch
    {
        (UnitType.Armor, BonusLevel.Low) => [WeatherState.Snow, WeatherState.Rain],
        (UnitType.Armor, BonusLevel.High) => [WeatherState.Snow, WeatherState.Rain, WeatherState.Heat],
        (UnitType.Naval, BonusLevel.Low) => [WeatherState.Snow],
        (UnitType.Naval, BonusLevel.High) => [WeatherState.Snow, WeatherState.Rain],
        _ => [],
    };

    /// <summary>Finds the penalty that weather takes off a ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: Only armor suffers, in snow or heat at its own hex, unless a tag for the state exempts it.</para>
    /// <para>When to use: When a ranged die's threshold is found.</para>
    /// <para>Expected outcome: 3 at low, 5 at high, and 0 for no penalty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The attacker's type.</param>
    /// <param name="weatherAtUnit">The weather at the attacker's hex.</param>
    /// <param name="tags">The attacker's tags.</param>
    /// <param name="level">The weather bonus level.</param>
    public static int RangedPenalty(UnitType type, WeatherState weatherAtUnit, ImmutableArray<WeatherState> tags, BonusLevel level) =>
        level != BonusLevel.Off && type == UnitType.Armor && weatherAtUnit is WeatherState.Snow or WeatherState.Heat && !tags.Contains(weatherAtUnit)
            ? PenaltyOf(level)
            : 0;

    /// <summary>Finds the penalty that weather takes off an air strike.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit suffers for snow, rain or heat at its base or at the target. A tag exempts it from that state only.</para>
    /// <para>When to use: When an air strike's threshold is found.</para>
    /// <para>Expected outcome: 3 at low, 5 at high, and 0 for no penalty. The penalty is not added twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weatherAtBase">The weather at the air unit's base.</param>
    /// <param name="weatherAtTarget">The weather at the target.</param>
    /// <param name="tags">The air unit's tags.</param>
    /// <param name="level">The weather bonus level.</param>
    public static int AirStrikePenalty(WeatherState weatherAtBase, WeatherState weatherAtTarget, ImmutableArray<WeatherState> tags, BonusLevel level) =>
        level != BonusLevel.Off && (Hurts(weatherAtBase, tags) || Hurts(weatherAtTarget, tags)) ? PenaltyOf(level) : 0;

    /// <summary>Finds how many hexes one ferry hop may cover.</summary>
    /// <remarks>
    /// <para>Purpose: Snow at the destination shortens the hop to 2 when the weather bonus is on at any level and the unit has no snow tag.</para>
    /// <para>When to use: When a ferry order is checked and when its route is planned.</para>
    /// <para>Expected outcome: 4 or 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weatherAtDestination">The weather at the hop's destination.</param>
    /// <param name="tags">The unit's tags.</param>
    /// <param name="level">The weather bonus level.</param>
    public static int FerryHopRange(WeatherState weatherAtDestination, ImmutableArray<WeatherState> tags, BonusLevel level)
    {
        GameLog.Trace("Finding the ferry hop range for {0} weather at {1}", weatherAtDestination, level);
        return level != BonusLevel.Off && weatherAtDestination == WeatherState.Snow && !tags.Contains(WeatherState.Snow) ? 2 : 4;
    }

    /// <summary>Tells whether a state weakens an air strike.</summary>
    /// <remarks>
    /// <para>Purpose: Snow, rain and heat do, unless the unit has a tag for that state.</para>
    /// <para>When to use: By <see cref="AirStrikePenalty"/>.</para>
    /// <para>Expected outcome: True when the state weakens the strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weather">The state at the base or the target.</param>
    /// <param name="tags">The unit's tags.</param>
    private static bool Hurts(WeatherState weather, ImmutableArray<WeatherState> tags) => weather != WeatherState.Mild && !tags.Contains(weather);

    /// <summary>Gives the attack penalty of a level.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two numbers in one place.</para>
    /// <para>When to use: By the penalty methods and by the weather rule of the prompt.</para>
    /// <para>Expected outcome: 3 for low and 5 for high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">A level that is not off.</param>
    public static int PenaltyOf(BonusLevel level) => level == BonusLevel.High ? 5 : 3;
}
