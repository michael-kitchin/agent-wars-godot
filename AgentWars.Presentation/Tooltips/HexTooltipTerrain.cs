using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.State;
using AgentWars.Core.Combat;
using AgentWars.Core.Strength;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Writes the Features, Terrain, Weather and Effects lines of a hex tooltip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's lines about what a hex is made of and what that does to orders.</para>
/// <para>When to use: By <see cref="HexTooltip"/>.</para>
/// <para>Expected outcome: A line, or null where the reference leaves it out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HexTooltipTerrain
{
    /// <summary>The label of the ground and naval cover clause.</summary>
    private const string GroundNavalCover = "Ground & Naval Cover";

    /// <summary>The label of the air cover clause.</summary>
    private const string AirCover = "Air Cover";

    /// <summary>The most terrain kinds that the mix names before it shortens.</summary>
    private const int MixKindLimit = 3;

    /// <summary>Gives the Features line.</summary>
    /// <remarks>
    /// <para>Purpose: Names the airports and seaports of an explored hex, with their counts.</para>
    /// <para>When to use: For a hex of the strategic map.</para>
    /// <para>Expected outcome: A line such as Features: Airports (2), Seaports (1), or null. A land hex whose seaport has no sea next to it reads Seaports (no sea access) in place of the count, as the reference's own document says. The reference's code never showed it on the strategic map, because its count summary took the place (fixed, the user's decision).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun>? Features(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.IsExplored(cell) || !context.State.Infrastructure.TryGetValue(cell, out HexInfrastructure infrastructure))
        {
            return null;
        }

        List<string> parts = [];
        if (infrastructure.Airports > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"Airports ({infrastructure.Airports:N0})"));
        }

        if (infrastructure.Seaports > 0)
        {
            // Boarding and unloading ask the same question: a land seaport needs the sea next to it, a coastal or water hex never does.
            bool noSea = context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain is not (TerrainKind.Coastal or TerrainKind.Water) && !hex.HasSeaAccess;
            parts.Add(noSea ? "Seaports (no sea access)" : string.Create(CultureInfo.InvariantCulture, $"Seaports ({infrastructure.Seaports:N0})"));
        }

        return parts.Count == 0 ? null : HexTooltipLine.Labeled("Features", string.Join(", ", parts));
    }

    /// <summary>Gives the Terrain line.</summary>
    /// <remarks>
    /// <para>Purpose: Names the mix of terrain inside the hex, each kind with its chip and its share. More than three kinds fold the rest into Other.</para>
    /// <para>When to use: For every hex of the strategic map.</para>
    /// <para>Expected outcome: A line such as Terrain: Forest (60%), Plains (40%).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun> Terrain(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return HexTooltipLine.Labeled("Terrain", "Unknown");
        }

        ImmutableArray<HexCell> children = HexGrid.Children(cell, context.Map.Profile.Resolutions.Tactical);
        Dictionary<TerrainKind, int> counts = [];
        foreach (HexCell child in children)
        {
            TerrainKind kind = context.Map.TacticalCells.TryGetValue(child, out TacticalCell tactical) ? tactical.Terrain : hex.Terrain;
            counts[kind] = counts.GetValueOrDefault(kind) + 1;
        }

        if (children.IsEmpty)
        {
            return HexTooltipLine.Labeled("Terrain", Share(hex.Terrain, 100));
        }

        List<KeyValuePair<TerrainKind, int>> entries = [.. counts.OrderByDescending(pair => pair.Value).ThenBy(pair => TerrainKindNames.Of(pair.Key), StringComparer.Ordinal)];
        int total = children.Length;
        List<IEnumerable<TipRun>> parts = [];
        foreach (KeyValuePair<TerrainKind, int> entry in entries.Take(entries.Count <= MixKindLimit ? entries.Count : 2))
        {
            parts.Add(Share(entry.Key, Percent(entry.Value, total)));
        }

        if (entries.Count > MixKindLimit)
        {
            int other = total - entries.Take(2).Sum(pair => pair.Value);
            parts.Add([new TipRun(string.Create(CultureInfo.InvariantCulture, $"Other ({Percent(other, total):N0}%)"))]);
        }

        return HexTooltipLine.Labeled("Terrain", HexTooltipLine.Joined(parts));
    }

    /// <summary>Gives the Weather line.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hex's weather this turn when the weather bonus is on and the viewer has explored the hex.</para>
    /// <para>When to use: For a hex of the strategic map.</para>
    /// <para>Expected outcome: A line with the weather's icon and word (Mild, Rain, Snow or Heat), or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun>? Weather(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        MatchBonuses bonuses = context.State.Settings.Bonuses;
        if (bonuses.Weather == BonusLevel.Off || !context.IsExplored(cell))
        {
            return null;
        }

        WeatherState weather = WeatherRules.StateAt(context.Map, cell, context.State.TurnNumber, bonuses.StartMonth);
        return HexTooltipLine.Labeled("Weather", [new TipRun(weather.ToString(), Icon: WeatherIcon(weather))]);
    }

    /// <summary>The odds of weather attrition on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Says before Ready what the weather here may cost, or that the viewer's city shelters.</para>
    /// <para>When to use: After the weather line.</para>
    /// <para>Expected outcome: Null with step losses or the weather bonus off, in mild weather, on a water hex, where no unit that rolls can stand, and on an unexplored hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The hex tip's facts.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun>? Attrition(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        MatchBonuses bonuses = context.State.Settings.Bonuses;
        if (!context.State.Settings.StepLosses || bonuses.Weather == BonusLevel.Off || !context.IsExplored(cell) || context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water)
        {
            return null;
        }

        WeatherState weather = WeatherRules.StateAt(context.Map, cell, context.State.TurnNumber, bonuses.StartMonth);
        if (weather == WeatherState.Mild)
        {
            return null;
        }

        if (context.Viewer is { } viewer && AttritionRules.IsShelteredHex(context.Map, context.State, cell, Owner.Of(viewer)))
        {
            return HexTooltipLine.Labeled("Attrition", "none here (city shelter)");
        }

        int percent = AttritionRules.Threshold(context.Map.Profile.Id, bonuses.Weather) * 100 / CombatValues.DieSides;
        string word = weather.ToString().ToLowerInvariant();
        return HexTooltipLine.Labeled("Attrition", string.Create(CultureInfo.InvariantCulture, $"{percent}% for infantry and armor without a {word} bonus"));
    }

    /// <summary>Gives the Effects line.</summary>
    /// <remarks>
    /// <para>Purpose: Says that armor must stop in rugged, arctic and city hexes, then the cover that the hex gives.</para>
    /// <para>When to use: For a hex of the strategic map.</para>
    /// <para>Expected outcome: A line such as Effects: Armored Movement, Ground &amp; Naval Cover, or null when every clause is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun>? Effects(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.Map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return null;
        }

        List<IEnumerable<TipRun>> clauses = [];
        if (hex.Traits.EndsArmorMove)
        {
            clauses.Add([new TipRun("Armored Movement", Icon: TipIcon.DoubleDown)]);
        }

        TerrainCoverPair pair = TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = TerrainKindNames.Of(hex.Terrain), IsRugged = hex.Traits.IsRugged, IsCity = hex.Traits.IsCity });
        AddCover(clauses, pair.Surface, GroundNavalCover);
        AddCover(clauses, pair.Air, AirCover);
        return clauses.Count == 0 ? null : HexTooltipLine.Labeled("Effects", HexTooltipLine.Joined(clauses));
    }

    /// <summary>Picks the chip of a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: Each map-key kind has its own chip before its name.</para>
    /// <para>When to use: By every line that names a terrain.</para>
    /// <para>Expected outcome: One of the swatch icons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    public static TipIcon Swatch(TerrainKind kind) => kind switch
    {
        TerrainKind.Water => TipIcon.SwatchWater,
        TerrainKind.Coastal => TipIcon.SwatchCoastal,
        TerrainKind.Wetlands => TipIcon.SwatchWetlands,
        TerrainKind.Forest => TipIcon.SwatchForest,
        TerrainKind.Mountain => TipIcon.SwatchMountain,
        TerrainKind.Desert => TipIcon.SwatchDesert,
        TerrainKind.Arctic => TipIcon.SwatchArctic,
        _ => TipIcon.SwatchPlains,
    };

    /// <summary>Picks the icon of a weather state.</summary>
    /// <remarks>
    /// <para>Purpose: Each state has an icon before its word.</para>
    /// <para>When to use: By every line that names weather.</para>
    /// <para>Expected outcome: One of the weather icons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weather">The weather state.</param>
    public static TipIcon WeatherIcon(WeatherState weather) => weather switch
    {
        WeatherState.Rain => TipIcon.WeatherRain,
        WeatherState.Snow => TipIcon.WeatherSnow,
        WeatherState.Heat => TipIcon.WeatherHeat,
        _ => TipIcon.WeatherMild,
    };

    /// <summary>Adds a cover clause when there is cover.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the clause with one arrow, or two for a value of two or more.</para>
    /// <para>When to use: By the cover line.</para>
    /// <para>Expected outcome: A clause in the list, or nothing for no cover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="clauses">The clauses so far.</param>
    /// <param name="value">The cover value.</param>
    /// <param name="label">The clause's label.</param>
    private static void AddCover(List<IEnumerable<TipRun>> clauses, int value, string label)
    {
        if (value > 0)
        {
            clauses.Add([new TipRun(label, Icon: value >= 2 ? TipIcon.DoubleUp : TipIcon.Up)]);
        }
    }

    /// <summary>Writes the share of one terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the name and the percent beside the kind's swatch.</para>
    /// <para>When to use: By the terrain mix.</para>
    /// <para>Expected outcome: The runs of one entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    /// <param name="percent">The percent of the hex.</param>
    private static IEnumerable<TipRun> Share(TerrainKind kind, int percent)
    {
        string name = TerrainKindNames.Of(kind);
        yield return new TipRun(string.Create(CultureInfo.InvariantCulture, $"{char.ToUpperInvariant(name[0])}{name[1..]} ({percent:N0}%)"), Icon: Swatch(kind));
    }

    /// <summary>Rounds a share to a whole percent.</summary>
    /// <remarks>
    /// <para>Purpose: Rounds halves up like the reference's <c>Math.round</c>.</para>
    /// <para>When to use: By the terrain mix.</para>
    /// <para>Expected outcome: The percent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The part.</param>
    /// <param name="total">The whole.</param>
    private static int Percent(int count, int total) => (int)Math.Floor((count * 100.0 / total) + 0.5);
}
