using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>Assesses the sub-units of a seat for the battle briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildLightweightTacticalUnitAssessments</c> and its narrative: a cheap read of each own sub-unit, with the nearest enemies, one threat, the shot it could take and its bonus and weather fields.</para>
/// <para>When to use: Once for each battle consultation, before the unit status table and the attention flags.</para>
/// <para>Expected outcome: One <see cref="UnitAssessment"/> for each own sub-unit, in the battle's order, in the shape the strategic briefing reads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleAssessments
{
    /// <summary>The most sentences the narrative holds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference cuts the narrative to five sentences.</para>
    /// <para>When to use: By <see cref="Narrative"/>.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int NarrativeSentences = 5;

    /// <summary>Assesses every sub-unit of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Units that share a cell, a type and a carrier read the same enemies, so the scan runs once for each such stack and the unit's own fields are added to a copy.</para>
    /// <para>When to use: By the battle briefing.</para>
    /// <para>Expected outcome: The assessments, one for each own sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="codes">The strategic map's codes, which the assessments carry and a battle never reads.</param>
    public static ImmutableArray<UnitAssessment> For(BattleView view, MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(codes);
        GameLog.Debug("Assessing the sub-units of {0} in battle {1}", view.Seat, view.Battle.Id);
        List<SubUnit> enemies = [.. view.Battle.SubUnits.Where(unit => unit.Owner != view.Own)];
        Dictionary<string, JsonObject> byStack = [];
        List<UnitAssessment> found = [];
        foreach (SubUnit unit in view.Battle.SubUnits.Where(unit => unit.Owner == view.Own))
        {
            HexCell cell = view.Anchor(unit);
            string key = $"{cell}|{unit.Type}|{unit.EmbarkedOn}";
            if (!byStack.TryGetValue(key, out JsonObject? scanned))
            {
                scanned = Scan(view, unit, cell, enemies);
                byStack[key] = scanned;
            }

            found.Add(new UnitAssessment(unit.Id.ToString(), WithFields(view, scanned, unit, cell), codes));
        }

        return [.. found];
    }

    /// <summary>Writes the briefing's opening sentences.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTacticalBriefingNarrative</c>: the beat, the unit counts, how many are in contact or face a critical threat, and what to review.</para>
    /// <para>When to use: By the battle briefing, after the assessments.</para>
    /// <para>Expected outcome: At most five sentences joined by one space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="assessments">The assessments of the seat's sub-units.</param>
    public static string Narrative(BattleView view, IReadOnlyList<UnitAssessment> assessments)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(assessments);
        GameLog.Trace("Writing the narrative of battle {0}", view.Battle.Id);
        int own = view.Battle.SubUnits.Count(unit => unit.Owner == view.Own);
        int other = view.Battle.SubUnits.Length - own;
        bool anyAir = view.Battle.SubUnits.Any(unit => unit.Owner == view.Own && unit.Type == UnitType.Air);
        int inContact = assessments.Count(a => a.Result["threats"] is JsonArray { Count: > 0 } && a.Result["nearbyEnemies"] is JsonArray enemies
            && enemies.Any(row => Flag(row, "inRangedRange") || Flag(row, "inMeleeRange")));
        int critical = assessments.Count(a => a.Severities.Contains("critical"));
        List<string> sentences = [$"Tactical beat {view.Battle.Beat}: you command {own} sub-unit(s); enemy sub-units in this battle: {other} (full visibility)."];
        if (inContact > 0)
        {
            sentences.Add($"{inContact} of your sub-units are in or near direct combat range.");
        }

        if (critical > 0)
        {
            sentences.Add($"{critical} sub-unit(s) face a critical threat and require immediate attention.");
        }

        sentences.Add($"Review the unit status table, attention flags, and operational map below, then issue {(anyAir ? "explicit_move, ranged_attack, and air strikes" : "explicit_move and ranged_attack")} as needed this beat.");
        return string.Join(' ', sentences.Take(NarrativeSentences));
    }

    /// <summary>Reads a true flag of a row.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the narrative's counts short.</para>
    /// <para>When to use: By <see cref="Narrative"/>.</para>
    /// <para>Expected outcome: True when the row holds the flag as true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">An enemy row.</param>
    /// <param name="name">The flag's name.</param>
    private static bool Flag(JsonNode? row, string name) => row?[name] is JsonValue value && value.TryGetValue(out bool flag) && flag;

    /// <summary>Scans the enemies around one sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>assessTacticalOpponentUnit</c>: the enemies by distance with the reach of the unit, one threat for the nearest and the shot the unit could take.</para>
    /// <para>When to use: By <see cref="For"/> once for each stack.</para>
    /// <para>Expected outcome: The assessment without the bonus fields of the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="cell">The cell it fires from.</param>
    /// <param name="enemies">The enemy sub-units.</param>
    private static JsonObject Scan(BattleView view, SubUnit unit, HexCell cell, List<SubUnit> enemies)
    {
        IReadOnlySet<HexCell> footprint = view.Area.CellSet;
        List<(SubUnit Enemy, int Distance, bool Ranged)> nearby = [];
        foreach (SubUnit enemy in enemies)
        {
            HexCell there = view.Anchor(enemy);
            if (HexRange.Distance(cell, there) is not { } distance)
            {
                GameLog.Debug("A distance in battle {0} cannot be measured, so the enemy is left out", view.Battle.Id);
                continue;
            }

            nearby.Add((enemy, distance, FireTerrain.DirectShotPasses(view.Context.Terrain, footprint, unit.Type, cell, there)));
        }

        List<(SubUnit Enemy, int Distance, bool Ranged)> ordered = [.. nearby.OrderBy(row => row.Distance)];
        JsonArray threats = [];
        if (ordered.Count > 0)
        {
            (SubUnit enemy, int distance, bool ranged) = ordered[0];
            string severity = distance <= 1 ? "critical" : ranged || distance <= 2 ? "moderate" : "low";
            threats.Add(new JsonObject { ["description"] = $"Enemy {enemy.Id} at distance {distance}", ["severity"] = severity, ["sourceUnit"] = enemy.Id.ToString() });
        }

        if (unit.EmbarkedOn is { } carrier)
        {
            threats.Add(new JsonObject { ["description"] = $"Embarked on {carrier}; cannot march independently until debarked", ["severity"] = "low", ["sourceUnit"] = carrier.ToString() });
        }

        return new JsonObject
        {
            ["status"] = "ok",
            ["unit"] = new JsonObject { ["unitId"] = unit.Id.ToString(), ["type"] = unit.Type.ToString().ToLowerInvariant(), ["position"] = view.Area.TryCode(cell), ["currentStandingOrder"] = null },
            ["nearbyEnemies"] = new JsonArray([.. ordered.Select(row => (JsonNode)UnitBonusFields.AddStrength(new JsonObject
            {
                ["unitId"] = row.Enemy.Id.ToString(),
                ["hexDistance"] = row.Distance,
                ["inRangedRange"] = row.Ranged,
                ["inMeleeRange"] = row.Distance <= 1,
                ["confidence"] = "current",
            }, row.Enemy.Type, row.Enemy.StepsLost, view.Context.State.Settings))]),
            ["threats"] = threats,
            ["canAttackThisTurn"] = CanAttack(view, unit),
        };
    }

    /// <summary>Lists the shot a sub-unit could take.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>tacticalCanAttackRows</c>: the closest enemy the unit could shoot, and nothing for a missile or a unit with no legal target.</para>
    /// <para>When to use: By <see cref="Scan"/>.</para>
    /// <para>Expected outcome: An array of at most one row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="unit">The sub-unit.</param>
    private static JsonArray CanAttack(BattleView view, SubUnit unit)
    {
        if (unit.Type == UnitType.Missile || RangedTargets.PickClosestEnemy(view.Context, unit.Id) is not { } target)
        {
            return [];
        }

        SubUnit? enemy = view.Battle.SubUnits.FirstOrDefault(other => other.Cell == target && other.Owner != unit.Owner);
        return enemy is null
            ? []
            : [new JsonObject { ["unitId"] = enemy.Id.ToString(), ["attackType"] = unit.Type == UnitType.Air ? "air_strike" : "ranged", ["reason"] = string.Empty }];
    }

    /// <summary>Copies a scanned assessment for one unit and adds the unit's own fields.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cloneTacticalAssessmentForStackedUnit</c> and the fields added to a scan: the unit's ID and position, its weather, its origin and terrain bonus, its tech level and, with step losses on, its hits left.</para>
    /// <para>When to use: By <see cref="For"/> for every sub-unit.</para>
    /// <para>Expected outcome: A copy that the caller may keep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="scanned">The assessment of the unit's stack.</param>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="cell">The cell it fires from.</param>
    private static JsonObject WithFields(BattleView view, JsonObject scanned, SubUnit unit, HexCell cell)
    {
        var copy = (JsonObject)scanned.DeepClone();
        JsonObject fields = copy["unit"] as JsonObject ?? throw new InvalidOperationException("A scanned assessment holds no unit.");
        fields["unitId"] = unit.Id.ToString();
        Battle battle = view.Battle;
        if (battle.WeatherLevel != BonusLevel.Off)
        {
            fields["weatherTags"] = new JsonArray([.. view.Context.FactsOf(unit).Tags.Select(tag => (JsonNode)UnitBonusFields.WeatherName(tag))]);
            if (battle.Weather is { } weather)
            {
                fields["weatherHere"] = UnitBonusFields.WeatherName(weather);
            }
        }

        BattleBonusFields.Add(fields, view.Context, unit, cell);
        UnitBonusFields.AddStrength(fields, unit.Type, unit.StepsLost, view.Context.State.Settings);
        return copy;
    }
}
