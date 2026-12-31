using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The assess_unit tool of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalAssessUnit.ts</c>: one sub-unit's picture under battle range, terrain and march rules. It says which enemies the sub-unit can shoot and which can shoot it this beat, whether it can make contact this beat, and the beats to reach each unit.</para>
/// <para>When to use: When a battle consultation calls assess_unit.</para>
/// <para>Expected outcome: The answer object, with cells written as the battle's codes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleAssessTool
{
    /// <summary>The radius when the model gives none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's default.</para>
    /// <para>When to use: When the radius is missing or not a positive number.</para>
    /// <para>Expected outcome: Four cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int DefaultRadius = 4;

    /// <summary>One unit near the assessed one.</summary>
    /// <remarks>
    /// <para>Purpose: Holds a unit with its measured distance until the lists are sorted.</para>
    /// <para>When to use: Inside <see cref="Run"/>.</para>
    /// <para>Expected outcome: A positional record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Unit">The unit</param>
    /// <param name="Cell">The cell it is measured from</param>
    /// <param name="Distance">Its distance in grid hops</param>
    private sealed record Near(SubUnit Unit, HexCell Cell, int Distance);

    /// <summary>Answers an assess_unit call in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the unit block, the nearby enemies and friendlies, the threats and the attack rows.</para>
    /// <para>When to use: When a battle consultation calls assess_unit.</para>
    /// <para>Expected outcome: The answer, or the refusal for a missing or unknown unit id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="view">The battle view</param>
    public static JsonObject Run(JsonNode? arguments, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Answering an assess_unit call in battle {0}", view.Battle.Id);
        if (string.IsNullOrEmpty(ToolArguments.Text(arguments, "unitId")) || ToolArguments.Text(arguments, "unitId") is not { } name)
        {
            return ToolArguments.Error("assess_unit requires unitId (string)");
        }

        if (view.Find(name) is not { } self)
        {
            return ToolArguments.Error($"Unit not found: {name}");
        }

        int radius = Radius(arguments);
        HexCell selfCell = view.Anchor(self);
        bool embarkedAtSea = ReturnFire.IsEmbarkedLandExcluded(view.Context.Terrain, view.Battle.SubUnits, self);
        int? selfRange = self.Type == UnitType.Air ? null : embarkedAtSea ? 0 : FireTerrain.MaxRange(view.Context.Terrain, self.Type, selfCell);
        int selfBudget = self.Type == UnitType.Air || self.EmbarkedOn is not null ? 0 : BattleMarch.Estimate(view, self, selfCell).Budget;
        List<Near> nearby = [];
        foreach (SubUnit other in view.Battle.SubUnits.Where(candidate => candidate.Id != self.Id))
        {
            HexCell otherCell = view.Anchor(other);
            if (HexRange.Distance(selfCell, otherCell) is not { } distance)
            {
                GameLog.Debug("A distance in battle {0} cannot be measured, so the unit is left out", view.Battle.Id);
                continue;
            }

            if (distance <= radius)
            {
                nearby.Add(new Near(other, otherCell, distance));
            }
        }

        List<Near> ordered = [.. nearby.OrderBy(near => near.Distance).ThenBy(near => near.Unit.Id.ToString(), ReferenceOrder.Comparer)];
        List<(JsonObject Row, JsonObject Threat, JsonObject Attack)> enemies = [.. ordered.Where(near => near.Unit.Owner != self.Owner).Select(near => Enemy(view, self, near, selfRange))];
        List<JsonObject> threats = [.. enemies.Select(enemy => enemy.Threat).OrderBy(threat => Rank(threat["severity"]?.GetValue<string>()))];
        if (self.EmbarkedOn is { } carrier)
        {
            threats.Add(new JsonObject
            {
                ["description"] = $"Embarked on {carrier}; cannot march independently until debarked",
                ["severity"] = "low",
                ["sourceUnit"] = carrier.ToString(),
            });
        }

        return new JsonObject
        {
            ["status"] = "ok",
            ["error"] = null,
            ["unit"] = Describe(view, self, selfCell, selfBudget, selfRange),
            ["nearbyEnemies"] = new JsonArray([.. enemies.Select(enemy => (JsonNode)enemy.Row)]),
            ["nearbyFriendlies"] = new JsonArray([.. ordered.Where(near => near.Unit.Owner == self.Owner).Select(near => (JsonNode)UnitBonusFields.AddStrength(Friend(view, near, self), near.Unit.Type, near.Unit.StepsLost, view.Context.State.Settings))]),
            ["threats"] = new JsonArray([.. threats.Select(threat => (JsonNode)threat)]),
            ["canAttackThisBeat"] = new JsonArray([.. enemies.Select(enemy => (JsonNode)enemy.Attack)]),
        };
    }

    /// <summary>Reads the radius argument.</summary>
    /// <remarks>
    /// <para>Purpose: A positive finite number is floored, and anything else means the default.</para>
    /// <para>When to use: Before the scan.</para>
    /// <para>Expected outcome: The radius in cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    private static int Radius(JsonNode? arguments) =>
        ToolArguments.Find(arguments, "radius") is JsonValue { } value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out double number) && number > 0 && double.IsFinite(number)
            ? (int)Math.Min(int.MaxValue, Math.Floor(number))
            : DefaultRadius;

    /// <summary>Ranks a threat severity for sorting.</summary>
    /// <remarks>
    /// <para>Purpose: The most urgent threats come first.</para>
    /// <para>When to use: When the threats are sorted.</para>
    /// <para>Expected outcome: 0 for critical, 1 for moderate, 2 for low, 9 for anything else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="severity">The severity text</param>
    private static int Rank(string? severity) => severity switch { "critical" => 0, "moderate" => 1, "low" => 2, _ => 9 };

    /// <summary>Tells whether one sub-unit can fire at another this beat.</summary>
    /// <remarks>
    /// <para>Purpose: The same reach rules as battle fire: ground and naval use battle range, terrain and line of sight, and air needs an intact airport. Cargo embarked at sea neither fires nor can be hit by ground or naval fire.</para>
    /// <para>When to use: For both directions of a pair.</para>
    /// <para>Expected outcome: True when the shot is legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="shooter">The shooter</param>
    /// <param name="target">The target</param>
    private static bool CanFire(BattleView view, SubUnit shooter, SubUnit target)
    {
        IReadOnlyList<SubUnit> all = view.Battle.SubUnits;
        if (ReturnFire.IsEmbarkedLandExcluded(view.Context.Terrain, all, shooter))
        {
            return false;
        }

        if (shooter.Type != UnitType.Air && ReturnFire.IsEmbarkedLandExcluded(view.Context.Terrain, all, target))
        {
            return false;
        }

        return ReturnFire.CanFireAt(view.Context, shooter with { Cell = view.Anchor(shooter) }, view.Anchor(target));
    }

    /// <summary>Estimates the march from one sub-unit to another's cell.</summary>
    /// <remarks>
    /// <para>Purpose: Beats-to-reach use the planner of a Ready march.</para>
    /// <para>When to use: For reach and contact fields.</para>
    /// <para>Expected outcome: Null for air and for embarked cargo, which cannot march alone, otherwise the estimate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="mover">The sub-unit that marches</param>
    /// <param name="target">The sub-unit it marches to</param>
    private static MarchEstimate? March(BattleView view, SubUnit mover, SubUnit target) =>
        mover.Type == UnitType.Air || mover.EmbarkedOn is not null ? null : BattleMarch.Estimate(view, mover, view.Anchor(target));

    /// <summary>Gives the beats of an estimate, or null when the target cannot be reached.</summary>
    /// <remarks>
    /// <para>Purpose: One null rule for every beats field.</para>
    /// <para>When to use: When the march estimates are written.</para>
    /// <para>Expected outcome: A non-negative count or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="estimate">The estimate, or null</param>
    private static int? Beats(MarchEstimate? estimate) => estimate is { Reachable: true } found ? found.EstimatedBeats : null;

    /// <summary>Builds one enemy row with its threat and its attack row.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the per-enemy rules in one place. The threat is critical when the enemy can fire on the unit or enter its cell this beat, moderate when it is at most two beats or two cells away, and low otherwise.</para>
    /// <para>When to use: For each enemy inside the radius.</para>
    /// <para>Expected outcome: The three objects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="self">The assessed sub-unit</param>
    /// <param name="near">The enemy and its distance</param>
    /// <param name="selfRange">The assessed sub-unit's range this beat</param>
    private static (JsonObject Row, JsonObject Threat, JsonObject Attack) Enemy(BattleView view, SubUnit self, Near near, int? selfRange)
    {
        SubUnit enemy = near.Unit;
        bool inRange = CanFire(view, self, enemy);
        bool inEnemyRange = CanFire(view, enemy, self);
        MarchEstimate? mine = March(view, self, enemy);
        MarchEstimate? theirs = March(view, enemy, self);
        int? theirBeats = Beats(theirs);
        bool enemyEnters = theirs is { ReachableThisBeat: true };
        string severity = inEnemyRange || enemyEnters ? "critical" : (theirBeats is <= 2) || near.Distance <= 2 ? "moderate" : "low";
        string label = $"{enemy.Id} ({TypeName(enemy.Type)})";
        string description = $"{label} is {near.Distance} cell(s) away";
        if (inEnemyRange)
        {
            description = $"{label} can fire on this unit this beat";
        }
        else if (enemyEnters)
        {
            description = $"{label} can reach this unit's cell this beat";
        }
        else if (theirBeats is { } beats)
        {
            description += $", about {beats} beat(s) from reaching this unit";
        }

        JsonObject row = new()
        {
            ["unitId"] = enemy.Id.ToString(),
            ["type"] = TypeName(enemy.Type),
            ["position"] = view.Area.TryCode(near.Cell),
            ["hexDistance"] = near.Distance,
            ["inRangedRange"] = inRange,
            ["inEnemyRangedRange"] = inEnemyRange,
            ["canEnterCellThisBeat"] = mine is { ReachableThisBeat: true },
            ["estimatedBeatsToReach"] = Beats(mine),
            ["estimatedBeatsToReachYou"] = theirBeats,
            ["embarkedOnSubUnitId"] = enemy.EmbarkedOn?.ToString(),
        };
        JsonObject threat = new() { ["description"] = description, ["severity"] = severity, ["sourceUnit"] = enemy.Id.ToString() };
        JsonObject attack = new()
        {
            ["unitId"] = enemy.Id.ToString(),
            ["attackType"] = inRange ? (self.Type == UnitType.Air ? "air_strike" : "ranged") : "none",
            ["reason"] = inRange ? string.Empty : OutOfReach(view, self, enemy, near.Distance, selfRange),
        };
        UnitBonusFields.AddStrength(row, enemy.Type, enemy.StepsLost, view.Context.State.Settings);
        return (row, threat, attack);
    }

    /// <summary>Explains why a unit cannot fire on one enemy this beat.</summary>
    /// <remarks>
    /// <para>Purpose: Names the rule that blocks the shot, so the model does not read a misleading range figure.</para>
    /// <para>When to use: For the reason of an attack row of type none.</para>
    /// <para>Expected outcome: The airport text for air, the cargo text when either side is cargo embarked at sea, otherwise the distance and the range with the terrain caveat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="self">The assessed sub-unit</param>
    /// <param name="enemy">The enemy</param>
    /// <param name="distance">The distance between them</param>
    /// <param name="selfRange">The assessed sub-unit's range this beat</param>
    private static string OutOfReach(BattleView view, SubUnit self, SubUnit enemy, int distance, int? selfRange)
    {
        if (self.Type == UnitType.Air)
        {
            return "No intact airport at this air unit's base, so it cannot strike this beat";
        }

        IReadOnlyList<SubUnit> all = view.Battle.SubUnits;
        if (ReturnFire.IsEmbarkedLandExcluded(view.Context.Terrain, all, self))
        {
            return "Embarked at sea; cargo cannot fire until it lands";
        }

        if (ReturnFire.IsEmbarkedLandExcluded(view.Context.Terrain, all, enemy))
        {
            return "Target is cargo embarked at sea, which ranged fire cannot hit";
        }

        return $"Out of reach (distance {distance}, battle range {selfRange ?? 0}, terrain and line of sight apply)";
    }

    /// <summary>Builds one friendly row.</summary>
    /// <remarks>
    /// <para>Purpose: Names a friendly sub-unit and the beats it needs to reach the assessed one.</para>
    /// <para>When to use: For each friendly inside the radius.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="near">The friendly and its distance</param>
    /// <param name="self">The assessed sub-unit</param>
    private static JsonObject Friend(BattleView view, Near near, SubUnit self) => new()
    {
        ["unitId"] = near.Unit.Id.ToString(),
        ["type"] = TypeName(near.Unit.Type),
        ["position"] = view.Area.TryCode(near.Cell),
        ["hexDistance"] = near.Distance,
        ["estimatedBeatsToReachYou"] = Beats(March(view, near.Unit, self)),
    };

    /// <summary>Builds the unit block.</summary>
    /// <remarks>
    /// <para>Purpose: The assessed sub-unit's own facts, with the bonus fields of the match.</para>
    /// <para>When to use: Once for each answer.</para>
    /// <para>Expected outcome: The object, with the weather fields only when the weather bonus is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="self">The assessed sub-unit</param>
    /// <param name="cell">The cell it is measured from</param>
    /// <param name="budget">Its movement points this beat</param>
    /// <param name="range">Its range this beat</param>
    private static JsonObject Describe(BattleView view, SubUnit self, HexCell cell, int budget, int? range)
    {
        Battle battle = view.Battle;
        var unit = new JsonObject
        {
            ["unitId"] = self.Id.ToString(),
            ["type"] = TypeName(self.Type),
            ["position"] = view.Area.TryCode(cell),
            ["terrain"] = TerrainKindNames.Of(view.Context.Terrain.KindAt(cell)),
            ["movementPointsThisBeat"] = budget,
            ["rangedRangeThisBeat"] = range,
            ["embarkedOnSubUnitId"] = self.EmbarkedOn?.ToString(),
        };
        BattleBonusFields.Add(unit, view.Context, self, cell);
        UnitBonusFields.AddStrength(unit, self.Type, self.StepsLost, view.Context.State.Settings);
        if (battle.WeatherLevel == BonusLevel.Off)
        {
            return unit;
        }

        ImmutableArray<WeatherState> tags = view.Context.FactsOf(self).Tags;
        WeatherState here = battle.Weather ?? WeatherState.Mild;
        unit["weatherTags"] = new JsonArray([.. tags.Select(tag => (JsonNode)UnitBonusFields.WeatherName(tag))]);
        unit["weatherHere"] = battle.Weather is { } weather ? UnitBonusFields.WeatherName(weather) : null;
        unit["rangedAttackPenalized"] = WeatherRules.RangedPenalty(self.Type, here, tags, battle.WeatherLevel) > 0;
        unit["airStrikePenalizedAtBase"] = self.Type == UnitType.Air && WeatherRules.AirStrikePenalty(here, here, tags, battle.WeatherLevel) > 0;
        return unit;
    }

    /// <summary>Names a unit type as the reference writes it.</summary>
    /// <remarks>
    /// <para>Purpose: The answers print the type in lower case.</para>
    /// <para>When to use: For every type field.</para>
    /// <para>Expected outcome: The lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type</param>
    private static string TypeName(UnitType type) => type.ToString().ToLowerInvariant();
}
