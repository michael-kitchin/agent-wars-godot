using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Writes the Bonuses tip of a unit.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatUnitOriginTooltipHtml</c>: the unit's name, date of birth and mercenary line, then Bonuses with an Origin, Terrain, Weather and Tech row for each bonus that the match has on. A unit with no row says "None".</para>
/// <para>When to use: When the pointer rests on an origin flag in the stack callout or the selection panel, or on the coin of a single unit.</para>
/// <para>Expected outcome: A tip. A unit whose birth is not known has no tip, in Electron too.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BonusesTip
{
    /// <summary>Writes the tip.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each bonus option that is on and that the birth has a fact for.</para>
    /// <para>When to use: At show time, so that the tip reads the latest view.</para>
    /// <para>Expected outcome: The lines of the tip, or null when <paramref name="birth"/> is null.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for null bonuses.</para>
    /// </remarks>
    /// <param name="birth">What is known of the unit's birth, or null.</param>
    /// <param name="bonuses">The match's bonuses.</param>
    /// <param name="identity">The lines above the bonuses, or null for none.</param>
    public static TipText? Describe(BirthFacts? birth, MatchBonuses bonuses, UnitIdentity? identity = null)
    {
        ArgumentNullException.ThrowIfNull(bonuses);
        if (birth is null)
        {
            return null;
        }

        List<ImmutableArray<TipRun>> head = IdentityLines(birth, identity);
        List<ImmutableArray<TipRun>> rows = BonusRows(birth, bonuses);
        ImmutableArray<ImmutableArray<TipRun>>.Builder lines = ImmutableArray.CreateBuilder<ImmutableArray<TipRun>>();
        lines.AddRange(head);
        if (head.Count > 0)
        {
            lines.Add([new TipRun(string.Empty, TipRunStyle.SectionGap)]);
        }

        lines.Add([new TipRun("Bonuses:", TipRunStyle.Bold)]);
        if (rows.Count == 0)
        {
            lines.Add([new TipRun("None")]);
        }

        lines.AddRange(rows);
        if (identity is { Service.IsEmpty: false })
        {
            lines.Add([new TipRun(string.Empty, TipRunStyle.SectionGap)]);
            lines.AddRange(identity.Service);
        }

        return new TipText(lines.ToImmutable());
    }

    /// <summary>The icons of a unit's bonuses, for a place that has no room for the tip's words.</summary>
    /// <remarks>
    /// <para>Purpose: The stack callout shows them after each name, so units can be compared without hovering.</para>
    /// <para>When to use: For a row that names a unit. The origin has no icon here, because the row's flag shows it.</para>
    /// <para>Expected outcome: Tech, then terrain, then one icon for each weather tag, each only for a bonus that the match has on and the birth has a fact for, as the tip's rows are.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when <paramref name="bonuses"/> is null.</para>
    /// </remarks>
    /// <param name="birth">The birth facts, or null.</param>
    /// <param name="bonuses">The bonuses of the match.</param>
    public static ImmutableArray<TipIcon> Icons(BirthFacts? birth, MatchBonuses bonuses)
    {
        ArgumentNullException.ThrowIfNull(bonuses);
        if (birth is null)
        {
            return [];
        }

        ImmutableArray<TipIcon>.Builder icons = ImmutableArray.CreateBuilder<TipIcon>();
        if (bonuses.Tech != BonusLevel.Off && birth.Advanced is { } advanced)
        {
            icons.Add(advanced ? TipIcon.TechAdvanced : TipIcon.TechBasic);
        }

        if (bonuses.Terrain != BonusLevel.Off && birth.Terrain is { } terrain)
        {
            icons.Add(HexTooltipTerrain.Swatch(terrain));
        }

        if (bonuses.Weather != BonusLevel.Off && !birth.WeatherTags.IsDefaultOrEmpty)
        {
            icons.AddRange(birth.WeatherTags.Select(HexTooltipTerrain.WeatherIcon));
        }

        return icons.ToImmutable();
    }

    /// <summary>Writes the lines above the bonuses.</summary>
    /// <remarks>
    /// <para>Purpose: Unit, DOB, Mercenary, a battle's Sub-unit and Strength, each only when it has a value.</para>
    /// <para>When to use: By <see cref="Describe"/>.</para>
    /// <para>Expected outcome: Zero to five lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="birth">The birth, for the flag.</param>
    /// <param name="identity">The identity, or null.</param>
    private static List<ImmutableArray<TipRun>> IdentityLines(BirthFacts birth, UnitIdentity? identity)
    {
        List<ImmutableArray<TipRun>> lines = [];
        if (identity is null)
        {
            return lines;
        }

        string name = identity.Name.Trim();
        if (name.Length > 0)
        {
            lines.Add(HexTooltipLine.Labeled("Unit", [new TipRun(name, FlagCode: birth.FlagCode)]));
        }

        if (!string.IsNullOrWhiteSpace(identity.Formed))
        {
            lines.Add(HexTooltipLine.Labeled("DOB", identity.Formed.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(identity.Mercenary))
        {
            lines.Add(HexTooltipLine.Labeled("Mercenary", identity.Mercenary.Trim()));
        }

        if (identity.SubUnit is { } subUnit)
        {
            lines.Add(HexTooltipLine.Labeled("Sub-unit", subUnit));
        }

        if (identity.Strength is { } strength)
        {
            lines.Add(StrengthRow(strength));
        }

        return lines;
    }

    /// <summary>Writes the strength line.</summary>
    /// <remarks>
    /// <para>Purpose: "Strength: 2/3", the damage mark, then the repair price.</para>
    /// <para>When to use: By <see cref="IdentityLines"/>.</para>
    /// <para>Expected outcome: One line. The mark's picture draws a space after itself, so the price has none before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strength">The line's parts.</param>
    private static ImmutableArray<TipRun> StrengthRow(StrengthLine strength)
    {
        List<TipRun> runs = [new TipRun(strength.Numbers), new TipRun(" "), new TipRun(string.Empty, Icon: strength.Mark)];
        if (strength.RepairPrice is { } price)
        {
            runs.Add(new TipRun(string.Create(CultureInfo.InvariantCulture, $"(repair {price} points)")));
        }

        return HexTooltipLine.Labeled("Strength", runs);
    }

    /// <summary>Writes the rows under Bonuses.</summary>
    /// <remarks>
    /// <para>Purpose: Origin, Terrain, Weather and Tech, in that order.</para>
    /// <para>When to use: By <see cref="Describe"/>.</para>
    /// <para>Expected outcome: The rows for the options that are on and have a fact.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="birth">The birth.</param>
    /// <param name="bonuses">The match's bonuses.</param>
    private static List<ImmutableArray<TipRun>> BonusRows(BirthFacts birth, MatchBonuses bonuses)
    {
        List<ImmutableArray<TipRun>> rows = [];
        if (bonuses.Origin != BonusLevel.Off && !string.IsNullOrWhiteSpace(birth.Place))
        {
            rows.Add(HexTooltipLine.Labeled("Origin", [new TipRun(birth.Place.Trim(), FlagCode: birth.FlagCode)]));
        }

        if (bonuses.Terrain != BonusLevel.Off && birth.Terrain is { } terrain)
        {
            rows.Add(HexTooltipLine.Labeled("Terrain", [new TipRun(terrain.ToString(), Icon: HexTooltipTerrain.Swatch(terrain))]));
        }

        if (bonuses.Weather != BonusLevel.Off && !birth.WeatherTags.IsDefaultOrEmpty)
        {
            rows.Add(HexTooltipLine.Labeled("Weather", HexTooltipLine.Joined(birth.WeatherTags.Select(tag => (IEnumerable<TipRun>)[new TipRun(tag.ToString(), Icon: HexTooltipTerrain.WeatherIcon(tag))]))));
        }

        if (bonuses.Tech != BonusLevel.Off && birth.Advanced is { } advanced)
        {
            rows.Add(HexTooltipLine.Labeled("Tech", [new TipRun(advanced ? "Advanced" : "Basic", Icon: advanced ? TipIcon.TechAdvanced : TipIcon.TechBasic)]));
        }

        return rows;
    }
}
