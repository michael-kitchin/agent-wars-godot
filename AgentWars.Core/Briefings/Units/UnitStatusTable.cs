using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Units;

/// <summary>Writes the table of the seat's units, their nearest enemies and their threats.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>unitStatusTable.ts</c>, strategic mode. The Bonus column shows only when some unit has an origin or tech bonus, and the Weather column only when weather is on.</para>
/// <para>When to use: Once for each briefing, under the Unit Status and Threats heading.</para>
/// <para>Expected outcome: The table text, or the headers with the line <c>(No AI units)</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitStatusTable
{
    /// <summary>The text for a cell that has no value.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the position, type, severity and origin cells when the assessment has nothing to show.</para>
    /// <para>When to use: Wherever this table writes a cell that could be missing.</para>
    /// <para>Expected outcome: An em dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Dash = "—";

    /// <summary>The order in which the home weather tags are written.</summary>
    private static readonly string[] TagOrder = ["snow", "rain", "heat"];

    /// <summary>Writes the table.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each assessment, in the order given.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The table text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessments">The unit assessments.</param>
    /// <param name="standingOrdersActive">Whether standing orders are on.</param>
    /// <param name="bonuses">The match's bonus levels.</param>
    /// <param name="orderless">The orderless units that can take a mission, or null.</param>
    /// <param name="airStrikeRowUnitIds">The units with an air-strike row.</param>
    /// <param name="battle">Whether the table is for a tactical battle, where a unit never reads the one-turn grid budget and is never quiet.</param>
    public static string Build(IReadOnlyList<UnitAssessment> assessments, bool standingOrdersActive, MatchBonuses bonuses, OrderlessAction? orderless, IReadOnlySet<string> airStrikeRowUnitIds, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(bonuses);
        bool showBonus = assessments.Any(a => a.Unit?["originBonusHere"] is JsonArray || UnitAssessment.Text(a.Unit, "techLevel") is "basic" or "advanced");
        bool showWeather = assessments.Any(a => a.Unit?["weatherTags"] is JsonArray);
        bool showStrength = assessments.Any(a => a.Unit?["hitsLeft"] is not null);
        bool showRank = assessments.Any(a => a.Unit?["rank"] is not null);
        string header = $"| Unit ID | Type | Hex |{(showBonus ? " Bonus |" : string.Empty)}{(showWeather ? " Weather |" : string.Empty)}{(showStrength ? " Strength |" : string.Empty)}{(showRank ? " Rank |" : string.Empty)} Nearest enemy + distance | Threat severity | Action needed |";
        string separator = $"|---------|------|-----|{(showBonus ? "-------|" : string.Empty)}{(showWeather ? "---------|" : string.Empty)}{(showStrength ? "----------|" : string.Empty)}{(showRank ? "------|" : string.Empty)}---------------------------|-----------------|---------------|";
        if (assessments.Count == 0)
        {
            return $"{header}\n{separator}\n(No AI units)";
        }

        List<string> lines = [header, separator];
        foreach (UnitAssessment a in assessments)
        {
            string position = UnitAssessment.Text(a.Unit, "position") ?? Dash;
            string type = UnitAssessment.Text(a.Unit, "type") ?? Dash;
            bool needed = UnitRules.NeedsAction(a, standingOrdersActive, !battle, airStrikeRowUnitIds) || (orderless?.MissionNeeded(a) ?? false);
            string action = needed ? "yes" : "no";
            string actionCell = !battle && IsQuiet(a, standingOrdersActive, airStrikeRowUnitIds) ? $"{action} (quiet)" : action;
            string bonusCell = showBonus ? $" {BonusCell(a, bonuses)} |" : string.Empty;
            string weatherCell = showWeather ? $" {WeatherCell(a)} |" : string.Empty;
            string strengthCell = showStrength ? $" {StrengthCell(a)} |" : string.Empty;
            string rankCell = showRank ? $" {UnitAssessment.Text(a.Unit, "rank") ?? Dash} |" : string.Empty;
            lines.Add($"| {a.UnitId} | {type} | {position} |{bonusCell}{weatherCell}{strengthCell}{rankCell} {Nearest(a)} | {Severity(a)} | {actionCell} |");
        }

        return string.Join('\n', lines);
    }

    /// <summary>Reports whether a unit with a standing order needs nothing from the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isQuiet</c>, which marks a row as quiet beside the action text.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: True when standing orders are on, the unit has an order in good standing, and nothing but low threats is near.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The unit's assessment.</param>
    /// <param name="standingOrdersActive">Whether standing orders are on.</param>
    /// <param name="airStrikeRowUnitIds">The units with an air-strike row.</param>
    private static bool IsQuiet(UnitAssessment a, bool standingOrdersActive, IReadOnlySet<string> airStrikeRowUnitIds)
    {
        if (!standingOrdersActive || UnitRules.HasLegalAttackThisTurn(a) || UnitRules.HasListedAirStrike(a, airStrikeRowUnitIds) || StandingMarchReceding.Recedes(a))
        {
            return false;
        }

        if (a.Severities.Any(severity => severity != "low") || a.Order is null)
        {
            return false;
        }

        string? status = UnitAssessment.Text(a.Order, "status");
        return status is null or "" || !UnitRules.WarningStatuses.Contains(status);
    }

    /// <summary>Writes the nearest-enemy cell.</summary>
    /// <remarks>
    /// <para>Purpose: Names the enemy, the distance, how sure the contact is and when it was seen.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Text such as <c>a3-a1 @ 3 (current, seen t1)</c>, or a dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The unit's assessment.</param>
    private static string Nearest(UnitAssessment a)
    {
        JsonObject? enemy = a.NearestEnemy;
        if (enemy is null)
        {
            return Dash;
        }

        string seen = UnitAssessment.Number(enemy, "lastSeen") is { } turn ? $", seen t{ReferenceNumbers.ToText(turn)}" : string.Empty;
        string strength = enemy["hitsLeft"] is null ? string.Empty : $", strength {ReferenceNumbers.ToText(UnitAssessment.Number(enemy, "hitsLeft") ?? 0)}/{ReferenceNumbers.ToText(UnitAssessment.Number(enemy, "hits") ?? 0)}";
        return $"{UnitAssessment.Text(enemy, "unitId")} @ {ReferenceNumbers.ToText(UnitAssessment.Number(enemy, "hexDistance") ?? 0)} ({UnitAssessment.Text(enemy, "confidence") ?? "current"}{seen}{strength})";
    }

    /// <summary>Writes the worst threat severity.</summary>
    /// <remarks>
    /// <para>Purpose: Critical beats moderate, which beats low.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The severity, or a dash for no threat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The unit's assessment.</param>
    private static string Severity(UnitAssessment a) => a.Severities.Count == 0 ? Dash : a.Severities.Contains("critical") ? "critical" : a.Severities.Contains("moderate") ? "moderate" : "low";

    /// <summary>Writes the Bonus cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatBonusTableCellWithTech</c>: the origin clause, the tech clause, both joined by a semicolon, or a dash.</para>
    /// <para>When to use: By <see cref="Build"/> when the column shows.</para>
    /// <para>Expected outcome: Text such as <c>+2 origin; tech +2 attack</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The unit's assessment.</param>
    /// <param name="bonuses">The match's bonus levels.</param>
    private static string BonusCell(UnitAssessment a, MatchBonuses bonuses)
    {
        double amount = UnitAssessment.Number(a.Unit, "originBonusAmount") ?? 0;
        string[] sources = a.Unit?["originBonusHere"] is JsonArray array ? [.. array.Select(node => node?.GetValue<string>() ?? string.Empty)] : [];
        string origin = sources.Length > 0 && amount > 0 ? $"+{ReferenceNumbers.ToText(amount)} {string.Join(", ", sources)}" : Dash;
        bool advanced = UnitAssessment.Text(a.Unit, "techLevel") == "advanced";
        int attack = TechRules.AttackBonus(advanced, bonuses.Tech);
        int defense = TechRules.DefenseBonus(advanced, bonuses.Tech);
        string tech = attack == 0 && defense == 0 ? string.Empty : defense == 0 ? $"tech +{attack} attack" : $"tech +{attack} attack and defense";
        return tech.Length == 0 ? origin : origin == Dash ? tech : $"{origin}; {tech}";
    }

    /// <summary>Writes the Weather cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatBriefingWeatherCell</c>: the weather here, with the unit's home tags in brackets in the order snow, rain, heat.</para>
    /// <para>When to use: By <see cref="Build"/> when the column shows.</para>
    /// <para>Expected outcome: Text such as <c>Mild</c> or <c>Rain (Snow, Rain)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The unit's assessment.</param>
    private static string WeatherCell(UnitAssessment a)
    {
        string? raw = UnitAssessment.Text(a.Unit, "weatherHere");
        string? here = raw is "mild" or "rain" or "snow" or "heat" ? Label(raw) : null;
        HashSet<string> tags = a.Unit?["weatherTags"] is JsonArray array ? [.. array.Select(node => node?.GetValue<string>() ?? string.Empty)] : [];
        string tagText = string.Join(", ", TagOrder.Where(tags.Contains).Select(Label));
        return here is not null && tagText.Length > 0 ? $"{here} ({tagText})" : here ?? (tagText.Length > 0 ? tagText : "None");
    }

    /// <summary>The hits a unit has left out of the hits of its type.</summary>
    /// <remarks>
    /// <para>Purpose: The Strength column of a match with step losses.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Such as <c>2/3</c>, or a dash for a unit with no strength.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The assessment.</param>
    private static string StrengthCell(UnitAssessment a) =>
        UnitAssessment.Number(a.Unit, "hitsLeft") is { } left && UnitAssessment.Number(a.Unit, "hits") is { } hits
            ? $"{ReferenceNumbers.ToText(left)}/{ReferenceNumbers.ToText(hits)}"
            : Dash;

    /// <summary>Writes the label of a weather name.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatWeatherLabel</c>.</para>
    /// <para>When to use: By <see cref="WeatherCell"/>.</para>
    /// <para>Expected outcome: Rain, Snow, Heat or Mild.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weather">The lower-case weather name.</param>
    private static string Label(string weather) => weather switch { "rain" => "Rain", "snow" => "Snow", "heat" => "Heat", _ => "Mild" };
}
