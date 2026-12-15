using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Names what terrain, weather and cover do to the pointer's order.</summary>
/// <remarks>
/// <para>Purpose: Ports the strategic parts of <c>orderPreviewEffectsTooltip.ts</c>. A march lists what slows it, a ferry names snow, a ranged attack and an air strike list the weather that weakens them, and both add the cover that protects the target.</para>
/// <para>When to use: For an order that can be given, after the dwell.</para>
/// <para>Expected outcome: A tip, or null when nothing changes the order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderEffectsTip
{
    /// <summary>The words for ground and naval cover.</summary>
    private const string Cover = "Cover";

    /// <summary>Names what slows a march.</summary>
    /// <remarks>
    /// <para>Purpose: The weather that slows a selected unit and the stop hexes that armor enters share one Slower line.</para>
    /// <para>When to use: For a legal strategic march.</para>
    /// <para>Expected outcome: A Slower line, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The order.</param>
    public static TipText? March(OrderEffectsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        List<string> labels = [];
        foreach (OrderEffectsUnit unit in input.Units)
        {
            if (WeatherRules.Slows(unit.Type, unit.Weather, unit.Tags, input.Level))
            {
                AddDistinct(labels, unit.Weather.ToString());
            }
        }

        foreach (string word in input.StopWords)
        {
            AddDistinct(labels, word);
        }

        return labels.Count == 0 ? null : TipText.Of(HexTooltipLine.Labeled("Slower", OrderTipLabels.List(OrderTipLabels.Sorted(labels))));
    }

    /// <summary>Names snow when it shortens a ferry.</summary>
    /// <remarks>
    /// <para>Purpose: Snow at the destination cuts the hop from four hexes to two for a unit that is not used to it.</para>
    /// <para>When to use: For a legal ferry.</para>
    /// <para>Expected outcome: Effects and the snow icon, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The order.</param>
    public static TipText? Ferry(OrderEffectsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        bool shortened = input.Units.Any(unit => WeatherRules.FerryHopRange(input.TargetWeather, unit.Tags, input.Level) == 2);
        return shortened ? TipText.Of(HexTooltipLine.Labeled("Effects", [OrderTipLabels.Of("Snow")])) : null;
    }

    /// <summary>Names what weakens a ranged attack and what covers its target.</summary>
    /// <remarks>
    /// <para>Purpose: Opponents come first, then the attacker's weather and the target's cover for a surface shooter, then the odds.</para>
    /// <para>When to use: For a legal ranged attack.</para>
    /// <para>Expected outcome: Opponent, Effects, Cover and odds lines, or null when none exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The order.</param>
    public static TipText? Ranged(OrderEffectsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        List<string> labels = [];
        foreach (OrderEffectsUnit unit in input.Units)
        {
            if (WeatherRules.RangedPenalty(unit.Type, unit.Weather, unit.Tags, input.Level) > 0)
            {
                AddDistinct(labels, unit.Weather.ToString());
            }
        }

        bool surfaceShooter = input.Units.Any(unit => unit.Type != UnitType.Air);
        ImmutableArray<TipRun>?[] sections =
        [
            .. input.Roster.Select(line => (ImmutableArray<TipRun>?)line),
            EffectsLine(labels),
            surfaceShooter ? CoverLine(input.TargetCover, TerrainCoverShooter.Surface) : null,
            OddsLine(input.Odds),
        ];
        return Sections(sections);
    }

    /// <summary>Builds the Kill, Hurt and Loss line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the odds line of <c>composeRangedTargetTooltipHtml</c>: all three numbers or none.</para>
    /// <para>When to use: For a legal ranged attack.</para>
    /// <para>Expected outcome: The line, or null when a chance is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="odds">The odds, or null.</param>
    private static ImmutableArray<TipRun>? OddsLine(RangedTargetOdds? odds)
    {
        if (odds is not { KillPercent: { } kill, HurtPercent: { } hurt, LossPercent: { } loss })
        {
            return null;
        }

        return
        [
            new TipRun("Kill:", TipRunStyle.Bold),
            new TipRun(string.Create(CultureInfo.InvariantCulture, $" {kill}%, ")),
            new TipRun("Hurt:", TipRunStyle.Bold),
            new TipRun(string.Create(CultureInfo.InvariantCulture, $" {hurt}%, ")),
            new TipRun("Loss:", TipRunStyle.Bold),
            new TipRun(string.Create(CultureInfo.InvariantCulture, $" {loss}%")),
        ];
    }

    /// <summary>Names what weakens an air strike and what covers its target.</summary>
    /// <remarks>
    /// <para>Purpose: Snow, rain or heat at the base or at the target weakens the strike when the unit is not used to it.</para>
    /// <para>When to use: For a legal air strike.</para>
    /// <para>Expected outcome: An Effects line and a Cover line, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The order.</param>
    public static TipText? AirStrike(OrderEffectsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        List<string> labels = [];
        foreach (OrderEffectsUnit unit in input.Units)
        {
            if (WeatherRules.AirStrikePenalty(unit.Weather, input.TargetWeather, unit.Tags, input.Level) <= 0)
            {
                continue;
            }

            foreach (WeatherState weather in new[] { unit.Weather, input.TargetWeather })
            {
                if (weather != WeatherState.Mild && !unit.Tags.Contains(weather))
                {
                    AddDistinct(labels, weather.ToString());
                }
            }
        }

        return Sections(EffectsLine(labels), CoverLine(input.TargetCover, TerrainCoverShooter.Air));
    }

    /// <summary>Names the word that gives a place its cover.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>terrainCoverSourceLabel</c>.</para>
    /// <para>When to use: By the cover line, and by tests.</para>
    /// <para>Expected outcome: Rubble, Urban, Forest, Mountain or Wetlands, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">The place.</param>
    public static string? CoverSource(TerrainCoverPlace place)
    {
        ArgumentNullException.ThrowIfNull(place);
        if (place.IsRubble)
        {
            return "Rubble";
        }

        if (place.IsUrban)
        {
            return "Urban";
        }

        return TerrainCategories.FromTerrainKind(place.TerrainKind, "land") switch
        {
            TacticalMovementCategory.Forests => "Forest",
            TacticalMovementCategory.Mountains => "Mountain",
            TacticalMovementCategory.Wetlands => "Wetlands",
            _ => null,
        };
    }

    /// <summary>Builds the Cover line.</summary>
    /// <remarks>
    /// <para>Purpose: A line names the source of the cover, or leads with an arrow and Rugged or City when that flag lifts the column above the other sources.</para>
    /// <para>When to use: For a legal ranged attack or air strike at a hex that holds visible enemies.</para>
    /// <para>Expected outcome: The line, or null when the place has no cover against the shooter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">The target hex's cover place, or null.</param>
    /// <param name="shooter">The kind of fire.</param>
    private static ImmutableArray<TipRun>? CoverLine(TerrainCoverPlace? place, TerrainCoverShooter shooter)
    {
        if (place is null || TerrainCoverRules.CoverFor(place, shooter) <= 0)
        {
            return null;
        }

        int value = TerrainCoverRules.CoverFor(place, shooter);
        int without = TerrainCoverRules.CoverFor(place with { IsRugged = false, IsCity = false }, shooter);
        string? raise = null;
        if (place.IsCity && TerrainCoverRules.CoverFor(place with { IsRugged = false }, shooter) > without)
        {
            raise = "City";
        }
        else if (place.IsRugged && value > without)
        {
            raise = "Rugged";
        }

        if (raise is not null)
        {
            return HexTooltipLine.Labeled(Cover, [new TipRun(raise, Icon: value >= 2 ? TipIcon.DoubleUp : TipIcon.Up)]);
        }

        string? source = CoverSource(place);
        return source is null ? null : HexTooltipLine.Labeled(Cover, [OrderTipLabels.Of(source)]);
    }

    /// <summary>Builds the Effects line.</summary>
    /// <remarks>
    /// <para>Purpose: Shots and ferries do not say Slower.</para>
    /// <para>When to use: After the weather words are collected.</para>
    /// <para>Expected outcome: The line, or null for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="labels">The words.</param>
    private static ImmutableArray<TipRun>? EffectsLine(List<string> labels) => labels.Count == 0 ? null : HexTooltipLine.Labeled("Effects", OrderTipLabels.List(labels));

    /// <summary>Joins the lines that exist, with the standard gap.</summary>
    /// <remarks>
    /// <para>Purpose: Effects and Cover are independent, and either may be missing.</para>
    /// <para>When to use: By the shot tips.</para>
    /// <para>Expected outcome: A tip, or null when every section is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sections">The lines, some of them null.</param>
    internal static TipText? Sections(params ImmutableArray<TipRun>?[] sections)
    {
        List<ImmutableArray<TipRun>> present = [.. sections.Where(section => section is not null).Select(section => section!.Value)];
        return present.Count == 0 ? null : HexTooltipLine.Stack(present);
    }

    /// <summary>Adds a word once, in the order first seen.</summary>
    /// <remarks>
    /// <para>Purpose: A mixed selection should not repeat Snow for every unit.</para>
    /// <para>When to use: While the words are collected.</para>
    /// <para>Expected outcome: The word is in the list once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="labels">The list.</param>
    /// <param name="label">The word.</param>
    private static void AddDistinct(List<string> labels, string label)
    {
        if (!labels.Contains(label, StringComparer.Ordinal))
        {
            labels.Add(label);
        }
    }
}
