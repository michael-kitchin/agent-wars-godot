using AgentWars.Core.Geometry;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>Who the weather can wear down, and how likely that is.</summary>
/// <remarks>
/// <para>Purpose: The only place these rules appear, so that the turn, the client's forecast and the prompts ask the same questions.</para>
/// <para>When to use: By <see cref="WeatherAttrition"/> and by texts and marks about attrition.</para>
/// <para>Expected outcome: Nothing is exposed with step losses or the weather bonus off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AttritionRules
{
    /// <summary>The highest d20 face that costs a unit a step.</summary>
    /// <remarks>
    /// <para>Purpose: A turn is a month on the global map and a week on a regional one, so the odds differ.</para>
    /// <para>When to use: For a roll or its odds in percent, which is five times this number.</para>
    /// <para>Expected outcome: 10 or 20 on the global map and 2 or 5 elsewhere, and 0 with the weather bonus off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    /// <param name="weather">The weather bonus level.</param>
    public static int Threshold(string mapId, BonusLevel weather)
    {
        bool global = string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal);
        return weather switch
        {
            BonusLevel.Off => 0,
            BonusLevel.High => global ? 20 : 5,
            _ => global ? 10 : 2,
        };
    }

    /// <summary>Whether a unit's city shelters it from the weather.</summary>
    /// <remarks>
    /// <para>Purpose: A unit is safe in a hex its owner controls that has at least as many intact city cells as a ship needs to be built.</para>
    /// <para>When to use: By <see cref="IsExposed"/> and by the hex tip.</para>
    /// <para>Expected outcome: True when sheltered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The unit.</param>
    public static bool IsSheltered(GameMap map, MatchState state, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        return IsShelteredHex(map, state, unit.Cell, unit.Owner);
    }

    /// <summary>Whether a hex shelters the units of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: The same test as <see cref="IsSheltered"/>, for a hex with no unit in question.</para>
    /// <para>When to use: For the hex tip.</para>
    /// <para>Expected outcome: True when the owner controls the hex and it has enough intact city cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="owner">The owner.</param>
    public static bool IsShelteredHex(GameMap map, MatchState state, HexCell cell, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return state.Control.TryGetValue(cell, out Owner controller)
            && controller == owner
            && state.Infrastructure.GetValueOrDefault(cell).UrbanCells >= map.Profile.Rules.NavalMinUrbanCells;
    }

    /// <summary>Whether a unit rolls for attrition at the end of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry and armor of a seat, on foot, with a step to spare, in rain, snow or heat that they were not born to, and not sheltered.</para>
    /// <para>When to use: Before a roll, and for the client's forecast.</para>
    /// <para>Expected outcome: False with step losses or the weather bonus off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="turn">The turn whose weather counts.</param>
    public static bool IsExposed(GameMap map, MatchState state, MatchUnit unit, int turn)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        if (!state.Settings.StepLosses
            || state.Settings.Bonuses.Weather == BonusLevel.Off
            || unit.Type is not (UnitType.Infantry or UnitType.Armor)
            || unit.Owner.Seat is null
            || unit.Carrier is not null
            || UnitStrength.HitsLeft(state.Settings, unit) <= 1
            || RankBenefits.IgnoresWeather(state.Settings, unit.Type, ServiceLookup.Of(state, unit.Id)))
        {
            return false;
        }

        WeatherState weather = WeatherRules.StateAt(map, unit.Cell, turn, state.Settings.Bonuses.StartMonth);
        return weather != WeatherState.Mild
            && !WeatherRules.TagsFor(map, unit.Origin.StrategicCell).Contains(weather)
            && !IsSheltered(map, state, unit);
    }
}
