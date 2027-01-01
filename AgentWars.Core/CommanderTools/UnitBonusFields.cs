using System.Text.Json.Nodes;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.CommanderTools;

/// <summary>The origin, tech and weather fields that the assessment tools add to a unit.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>originBonusAssessment.ts</c> and the tech and weather fields of <c>assess_unit</c>. One place writes them, so the unit assessment and the briefing agree.</para>
/// <para>When to use: By the assessment tools when they describe a unit or a hex.</para>
/// <para>Expected outcome: Fields that appear only when their bonus is on, in the reference's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class UnitBonusFields
{
    /// <summary>Adds the origin bonus fields of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the model whether the unit fights at home and what that is worth.</para>
    /// <para>When to use: When the origin bonus is on; with it off nothing is added.</para>
    /// <para>Expected outcome: <c>originBonusHere</c>, <c>originBonusAmount</c> and <c>birthOrigin</c> on the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The object that gets the fields.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="map">The map.</param>
    /// <param name="bonuses">The match's bonuses.</param>
    public static void AddOrigin(JsonObject target, MatchUnit unit, GameMap map, MatchBonuses bonuses)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(bonuses);
        GameLog.Trace("Adding the origin fields of {0}", unit.Id);
        if (bonuses.Origin == BonusLevel.Off)
        {
            return;
        }

        int amount = OriginAmount(map, bonuses, unit, unit.Cell);
        target["originBonusHere"] = amount > 0 ? new JsonArray("origin") : new JsonArray();
        target["originBonusAmount"] = amount;
        target["birthOrigin"] = BirthPlace(unit.Origin);
    }

    /// <summary>Gives the origin bonus a unit would have on a hex, as the tools see it.</summary>
    /// <remarks>
    /// <para>Purpose: The origin bonus a unit would get in the hex, by the same rule as combat, so the estimate and the fight agree.</para>
    /// <para>When to use: By the assessment and estimate tools.</para>
    /// <para>Expected outcome: 0 when the bonus is off or the places differ, otherwise 2 for low and 4 for high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="bonuses">The match's bonuses.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="cell">The hex the unit would fight on.</param>
    public static int OriginAmount(GameMap map, MatchBonuses bonuses, MatchUnit unit, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(bonuses);
        ArgumentNullException.ThrowIfNull(unit);
        return HitNumbers.OriginBonus(map, bonuses, unit, cell);
    }

    /// <summary>Adds the tech level of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the model whether the unit was built in an advanced place.</para>
    /// <para>When to use: When the tech bonus is on; with it off nothing is added.</para>
    /// <para>Expected outcome: <c>techLevel</c> as <c>basic</c> or <c>advanced</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The object that gets the field.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="map">The map.</param>
    /// <param name="bonuses">The match's bonuses.</param>
    public static void AddTech(JsonObject target, MatchUnit unit, GameMap map, MatchBonuses bonuses)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(bonuses);
        GameLog.Trace("Adding the tech level of {0}", unit.Id);
        if (bonuses.Tech != BonusLevel.Off)
        {
            target["techLevel"] = TechRules.IsAdvanced(map, unit.Origin.StrategicCell) ? "advanced" : "basic";
        }
    }

    /// <summary>Adds the hits a unit has left, when step losses are on.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander how damaged a unit it sees is.</para>
    /// <para>When to use: For a row about a unit that is in view now, never a remembered one.</para>
    /// <para>Expected outcome: <c>hitsLeft</c> and <c>hits</c> are added, or nothing with the option off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The row.</param>
    /// <param name="unit">The unit, from the seat's view.</param>
    /// <param name="settings">The options of the match.</param>
    public static JsonObject AddStrength(JsonObject target, MatchUnit unit, MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return AddStrength(target, unit.Type, unit.StepsLost, settings);
    }

    /// <summary>Adds the hits left of a type that has lost some steps.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's sub-unit is not a world unit, so it gives its type and its own lost steps.</para>
    /// <para>When to use: When a row about a sub-unit goes into a tool answer or a briefing.</para>
    /// <para>Expected outcome: <c>hitsLeft</c> and <c>hits</c> with step losses on, and nothing with them off.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="target">The row.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    /// <param name="settings">The options of the match.</param>
    public static JsonObject AddStrength(JsonObject target, UnitType type, int stepsLost, MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.StepLosses)
        {
            target["hitsLeft"] = UnitStrength.HitsLeft(settings, type, stepsLost);
            target["hits"] = UnitStrength.MaxHits(settings, type);
        }

        return target;
    }

    /// <summary>Gives the lower-case name of a weather state.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes <c>mild</c>, <c>rain</c>, <c>snow</c> and <c>heat</c>.</para>
    /// <para>When to use: When weather goes into a tool answer.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The weather.</param>
    public static string WeatherName(WeatherState state) => state.ToString().ToLowerInvariant();

    /// <summary>Gives the text of the place a unit was born in.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>originPlaceLabelFor</c>. A country shows its name, and a subdivision shows its name and then its country.</para>
    /// <para>When to use: For the birth origin of a unit.</para>
    /// <para>Expected outcome: The label, or null when both names are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The unit's origin.</param>
    public static string? BirthPlace(UnitOrigin origin)
    {
        ArgumentNullException.ThrowIfNull(origin);
        string area = (origin.Area?.Name ?? origin.Country?.Name)?.Trim() ?? string.Empty;
        string country = origin.Country?.Name.Trim() ?? string.Empty;
        bool subdivision = !string.IsNullOrWhiteSpace(origin.SubdivisionCode);
        string label;
        if (!subdivision)
        {
            label = country.Length > 0 ? country : area;
        }
        else if (area.Length > 0 && country.Length > 0 && !string.Equals(area, country, StringComparison.Ordinal))
        {
            label = area + ", " + country;
        }
        else
        {
            label = area.Length > 0 ? area : country;
        }

        return label.Length > 0 ? label : null;
    }

    /// <summary>Tells whether a unit is on a hex that the reference counts as at sea for a land unit.</summary>
    /// <remarks>
    /// <para>Purpose: A land unit that rides a carrier over water does not take part in combat.</para>
    /// <para>When to use: By the combat estimate.</para>
    /// <para>Expected outcome: True for infantry or armor with a carrier on a water hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="map">The map.</param>
    public static bool IsEmbarkedAtSea(MatchUnit unit, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(map);
        return unit.Carrier is not null
            && unit.Type is Units.UnitType.Infantry or Units.UnitType.Armor
            && map.Hexes.TryGetValue(unit.Cell, out StrategicHex? hex)
            && hex.Terrain == Terrain.TerrainKind.Water;
    }
}
