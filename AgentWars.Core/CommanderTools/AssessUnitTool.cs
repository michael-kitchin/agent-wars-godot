using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Combat;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The assess_unit tool.</summary>
/// <remarks>
/// <para>Purpose: Ported from <c>executeAssessUnit</c>, strategic mode. It describes one unit, the units near it, and what threatens it.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: The unit, its nearby enemies and friends, the threats and what it can attack this turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AssessUnitTool
{
    /// <summary>The scan radius used when the call gives none, or gives one that is not a positive number.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's default search distance around the assessed unit.</para>
    /// <para>When to use: By <see cref="Radius"/> as the fallback.</para>
    /// <para>Expected outcome: 4 hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int DefaultRadius = 4;

    /// <summary>The stand-in distance for a unit whose straight hex distance cannot be measured.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's large sentinel, so such a unit passes the radius test and never counts as in range.</para>
    /// <para>When to use: When the hex distance between two cells is unknown, and to tell that case apart from a measured distance.</para>
    /// <para>Expected outcome: 999, far above any range or radius.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Unmeasured = 999;

    /// <summary>One unit near the assessed one, with how far away it is.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the facts of a row until the rows are sorted.</para>
    /// <para>When to use: Inside this tool.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Distance">The distance in hexes.</param>
    /// <param name="Row">The answer row.</param>
    private sealed record Near(int Distance, JsonObject Row);

    /// <summary>Answers a call of assess_unit.</summary>
    /// <remarks>
    /// <para>Purpose: Without fog of war, distances are straight hex counts to every unit. With it, they are route lengths within the radius.</para>
    /// <para>When to use: For each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering an assess_unit call");
        if (string.IsNullOrEmpty(ToolArguments.Text(arguments, "unitId")) || ToolArguments.Text(arguments, "unitId") is not { } name)
        {
            return ToolArguments.Error("assess_unit requires unitId (string)");
        }

        CommanderView view = workspace.View;
        MatchUnit? unit = view.Units.FirstOrDefault(candidate => string.Equals(StoredText.Of(candidate.Id), name, StringComparison.Ordinal));
        if (unit is null || !workspace.Map.Hexes.ContainsKey(unit.Cell))
        {
            return ToolArguments.Error($"Unit not found: {name}");
        }

        int radius = Radius(arguments);
        var scan = new Scan();
        if (workspace.State.Settings.FogOfWar)
        {
            ScanByRoute(workspace, unit, radius, scan);
        }
        else
        {
            ScanByHops(workspace, unit, scan);
        }

        JsonObject self = Describe(workspace, unit);
        return new JsonObject
        {
            ["status"] = "ok",
            ["error"] = null,
            ["unit"] = self,
            ["nearbyEnemies"] = new JsonArray([.. scan.Enemies.OrderBy(near => near.Distance).Select(near => (JsonNode)near.Row)]),
            ["nearbyFriendlies"] = new JsonArray([.. scan.Friendlies.OrderBy(near => near.Distance).Select(near => (JsonNode)near.Row)]),
            ["threats"] = new JsonArray([.. scan.Threats]),
            ["canAttackThisTurn"] = unit.Type == UnitType.Missile ? new JsonArray() : new JsonArray([.. scan.Attacks]),
        };
    }

    /// <summary>Reads the radius argument.</summary>
    /// <remarks>
    /// <para>Purpose: A finite number above 0 is cut to a whole number. Anything else gives 4.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The radius in hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    private static int Radius(JsonNode? arguments) =>
        ToolArguments.Find(arguments, "radius") is JsonValue { } value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out double number) && number > 0 && double.IsFinite(number)
            ? (int)Math.Min(int.MaxValue, Math.Floor(number))
            : DefaultRadius;

    /// <summary>Describes the assessed unit.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the <c>unit</c> object: place, terrain, budget, order, bonuses and weather.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The object, with the bonus fields only for bonuses that are on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unit">The unit.</param>
    private static JsonObject Describe(ConsultWorkspace workspace, MatchUnit unit)
    {
        GameMap map = workspace.Map;
        MatchBonuses bonuses = workspace.State.Settings.Bonuses;
        WeatherState here = WeatherRules.StateAt(map, unit.Cell, workspace.State.TurnNumber, bonuses.StartMonth);
        var self = new JsonObject
        {
            ["unitId"] = StoredText.Of(unit.Id),
            ["type"] = StoredText.Of(unit.Type),
            ["position"] = workspace.View.Codes.Code(unit.Cell),
            ["terrain"] = map.Hexes.TryGetValue(unit.Cell, out StrategicHex? hex) ? TerrainKindNames.Passability(hex.Terrain) : "land",
            ["movementBudget"] = MovementPace.Of(map, workspace.State).RangeOf(unit),
            ["currentStandingOrder"] = StandingOrderFields.For(workspace, unit),
        };
        UnitBonusFields.AddOrigin(self, unit, map, bonuses);
        UnitBonusFields.AddTech(self, unit, map, bonuses);
        UnitBonusFields.AddStrength(self, unit, workspace.State.Settings);
        if (workspace.State.Settings.StepLosses && unit.Type != UnitType.Missile && unit.Owner == Owner.Of(workspace.View.Seat))
        {
            self["rank"] = ServiceRanks.Word(ServiceRanks.Of(ServiceLookup.Of(workspace.State, unit.Id).FightsUnderFire));
        }

        if (bonuses.Weather == BonusLevel.Off)
        {
            return self;
        }

        ImmutableArray<WeatherState> tags = WeatherRules.TagsFor(map, unit.Origin.StrategicCell);
        self["weatherTags"] = new JsonArray([.. tags.Select(tag => (JsonNode)UnitBonusFields.WeatherName(tag))]);
        self["weatherHere"] = UnitBonusFields.WeatherName(here);
        self["rangedAttackPenalized"] = WeatherRules.RangedPenalty(unit.Type, here, tags, bonuses.Weather) > 0;
        self["airStrikePenalizedAtBase"] = unit.Type == UnitType.Air && WeatherRules.AirStrikePenalty(here, WeatherState.Mild, tags, bonuses.Weather) > 0;
        return self;
    }

    /// <summary>Collects the rows of a game without fog of war.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>collectOmniscientNearbyUnits</c>. Every unit counts, at its straight hex distance, with no radius.</para>
    /// <para>When to use: By <see cref="Run"/> when fog of war is off.</para>
    /// <para>Expected outcome: The scan holds a row for every other unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unit">The assessed unit.</param>
    /// <param name="scan">The scan that gets the rows.</param>
    private static void ScanByHops(ConsultWorkspace workspace, MatchUnit unit, Scan scan)
    {
        MovementPace pace = MovementPace.Of(workspace.Map, workspace.State);
        IReadOnlyList<MatchUnit> others = [.. workspace.View.Units.Where(other => other.Id != unit.Id)];
        Dictionary<HexCell, int> hops = HopsFrom(unit.Cell, others.Select(other => other.Cell));
        int myRange = StrategicRange(unit.Type);
        int myBudget = pace.RangeOf(unit);
        foreach (MatchUnit other in others)
        {
            if (!hops.TryGetValue(other.Cell, out int distance))
            {
                continue;
            }

            if (other.Owner != unit.Owner)
            {
                double? mine = TurnsFor(distance, myBudget);
                double? theirs = TurnsFor(distance, pace.RangeOf(other));
                scan.Enemies.Add(new Near(distance, EnemyRow(workspace, other, distance, distance, mine, myRange, other.Type)));
                scan.Threats.Add(Threat(other, theirs, distance <= StrategicRange(other.Type) || distance == 0, "at grid distance " + Count(distance)));
                if (distance <= myRange)
                {
                    scan.Attacks.Add(Attack(other, distance == 0 ? "melee" : "ranged", string.Empty));
                }
            }
            else
            {
                scan.Friendlies.Add(new Near(distance, FriendRow(workspace, other, distance, TurnsFor(distance, pace.RangeOf(other)))));
            }
        }
    }

    /// <summary>Collects the rows of a game with fog of war.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fog branch of <c>executeAssessUnit</c>. A unit counts when its route or its straight distance is within the radius, and the route length is what the answer shows.</para>
    /// <para>When to use: By <see cref="Run"/> when fog of war is on.</para>
    /// <para>Expected outcome: The scan holds the rows of the units within the radius.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unit">The assessed unit.</param>
    /// <param name="radius">The radius in hexes.</param>
    /// <param name="scan">The scan that gets the rows.</param>
    private static void ScanByRoute(ConsultWorkspace workspace, MatchUnit unit, int radius, Scan scan)
    {
        CommanderView view = workspace.View;
        var ground = new MovementGround(workspace.Map, view.Perspective.KnownDamage());
        MovementPace pace = MovementPace.Of(workspace.Map, workspace.State);
        int myRange = StrategicRange(unit.Type);
        foreach (MatchUnit other in view.Units.Where(candidate => candidate.Id != unit.Id))
        {
            int grid = HexRange.Distance(unit.Cell, other.Cell) ?? Unmeasured;
            if (grid > radius && grid != Unmeasured)
            {
                continue;
            }

            (int Distance, double Turns)? route = PathMeasure.Measure(ground, unit.Type, unit.Cell, other.Cell, pace.RangeOf(unit));
            bool routeWithin = route is { } found && found.Distance <= radius;
            if (!routeWithin && grid > radius)
            {
                continue;
            }

            int distance = route?.Distance ?? grid;
            if (other.Owner != unit.Owner)
            {
                (int Distance, double Turns)? back = PathMeasure.Measure(ground, other.Type, other.Cell, unit.Cell, pace.RangeOf(other));
                int theirBudget = pace.RangeOf(other);
                double? theirs = back is { } reverse ? reverse.Turns : route is not null && theirBudget > 0 ? Math.Ceiling(distance / (double)theirBudget) : null;
                bool shoots = grid <= StrategicRange(other.Type);
                scan.Enemies.Add(new Near(distance, EnemyRow(workspace, other, distance, grid == Unmeasured ? null : grid, route?.Turns, myRange, other.Type)));
                scan.Threats.Add(Threat(other, theirs, shoots || grid == 0, $"at grid distance {Count(grid)} (no path; e.g. different domain)"));
                scan.Attacks.Add(grid <= myRange
                    ? Attack(other, grid == 0 ? "melee" : "ranged", string.Empty)
                    : Attack(other, "none", $"Out of range (distance {Count(grid)}, {StoredText.Of(unit.Type)} range {Count(myRange)})"));
            }
            else if (routeWithin)
            {
                int budget = pace.RangeOf(other);
                (int Distance, double Turns)? coming = PathMeasure.Measure(ground, other.Type, other.Cell, unit.Cell, budget);
                double? turns = coming is { } arrival ? arrival.Turns : budget > 0 ? Math.Ceiling(distance / (double)budget) : null;
                scan.Friendlies.Add(new Near(distance, FriendRow(workspace, other, distance, turns)));
            }
        }
    }

    /// <summary>Gives the hop distance from one hex to a set of hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>gridHopDistancesFrom</c>, a breadth-first walk over the neighbors that stops when every target is reached.</para>
    /// <para>When to use: By <see cref="ScanByHops"/>.</para>
    /// <para>Expected outcome: A distance for the origin and for every hex that the walk reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The first hex.</param>
    /// <param name="targets">The hexes to reach.</param>
    internal static Dictionary<HexCell, int> HopsFrom(HexCell origin, IEnumerable<HexCell> targets)
    {
        var distance = new Dictionary<HexCell, int> { [origin] = 0 };
        HashSet<HexCell> remaining = [.. targets.Where(target => target != origin)];
        var queue = new Queue<HexCell>([origin]);
        while (queue.Count > 0 && remaining.Count > 0)
        {
            HexCell current = queue.Dequeue();
            int depth = distance[current];
            foreach (HexCell neighbor in HexGrid.Disk(current, 1))
            {
                if (neighbor == current || !distance.TryAdd(neighbor, depth + 1))
                {
                    continue;
                }

                queue.Enqueue(neighbor);
                remaining.Remove(neighbor);
            }
        }

        return distance;
    }

    /// <summary>Gives the turns a unit needs for a number of hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>estimatedTurnsFromGridDistance</c>.</para>
    /// <para>When to use: By <see cref="ScanByHops"/>.</para>
    /// <para>Expected outcome: 0 for no distance, null when the budget is below 1, otherwise the rounded-up turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The hexes.</param>
    /// <param name="budget">The steps of one turn.</param>
    private static double? TurnsFor(int distance, int budget) => distance <= 0 ? 0 : budget < 1 ? null : Math.Ceiling(distance / (double)budget);

    /// <summary>Gives the strategic range of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>getRange</c>: infantry and missiles have none.</para>
    /// <para>When to use: For the reach of a unit.</para>
    /// <para>Expected outcome: The range in hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    internal static int StrategicRange(UnitType type) => CombatValues.WeaponRange(type);

    /// <summary>Writes a count the way JavaScript prints it.</summary>
    /// <remarks>
    /// <para>Purpose: A turn count that is not finite prints as <c>Infinity</c> in a threat's text.</para>
    /// <para>When to use: When a number goes into a sentence.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    private static string Count(double value) => double.IsPositiveInfinity(value) ? "Infinity" : ((long)value).ToString(CultureInfo.InvariantCulture);

    /// <summary>Turns a count of turns into JSON.</summary>
    /// <remarks>
    /// <para>Purpose: A missing or infinite count is null in the answer.</para>
    /// <para>When to use: When a turn count goes into a row.</para>
    /// <para>Expected outcome: A number or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The count.</param>
    private static JsonValue? TurnsNode(double? turns) => turns is { } count && double.IsFinite(count) ? JsonValue.Create((long)count) : null;

    /// <summary>Writes the row of a nearby enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the field order of the reference.</para>
    /// <para>When to use: By the scans.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="other">The enemy.</param>
    /// <param name="distance">The distance shown.</param>
    /// <param name="grid">The straight distance, or null when it could not be measured.</param>
    /// <param name="turns">The turns the assessed unit needs to reach it.</param>
    /// <param name="myRange">The range of the assessed unit.</param>
    /// <param name="type">The enemy's type.</param>
    private static JsonObject EnemyRow(ConsultWorkspace workspace, MatchUnit other, int distance, int? grid, double? turns, int myRange, UnitType type)
    {
        var row = new JsonObject
        {
            ["unitId"] = StoredText.Of(other.Id),
            ["type"] = StoredText.Of(type),
            ["position"] = workspace.View.Codes.Code(other.Cell),
            ["hexDistance"] = distance,
        };
        if (grid is { } straight)
        {
            row["gridDistance"] = straight;
        }

        int measured = grid ?? Unmeasured;
        row["estimatedTurnsToReach"] = TurnsNode(turns);
        row["inRangedRange"] = measured <= myRange;
        row["inMeleeRange"] = measured == 0;
        row["inEnemyRangedRange"] = measured <= StrategicRange(other.Type);
        row["confidence"] = "current";
        row["lastSeen"] = workspace.State.TurnNumber;
        return UnitBonusFields.AddStrength(row, other, workspace.State.Settings);
    }

    /// <summary>Writes the row of a nearby friend.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the field order of the reference.</para>
    /// <para>When to use: By the scans.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="other">The friend.</param>
    /// <param name="distance">The distance shown.</param>
    /// <param name="turns">The turns the friend needs to reach the assessed unit.</param>
    private static JsonObject FriendRow(ConsultWorkspace workspace, MatchUnit other, int distance, double? turns) => new()
    {
        ["unitId"] = StoredText.Of(other.Id),
        ["type"] = StoredText.Of(other.Type),
        ["position"] = workspace.View.Codes.Code(other.Cell),
        ["hexDistance"] = distance,
        ["estimatedTurnsToReach"] = TurnsNode(turns),
    };

    /// <summary>Writes a threat.</summary>
    /// <remarks>
    /// <para>Purpose: An enemy that can shoot or fight at once is critical, one that arrives within two turns is moderate, and any other is low.</para>
    /// <para>When to use: By the scans, for each enemy.</para>
    /// <para>Expected outcome: The threat with its sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The enemy.</param>
    /// <param name="turnsToReachMe">The turns the enemy needs, or null.</param>
    /// <param name="immediate">True when the enemy can shoot or fight at once.</param>
    /// <param name="fallback">The text for an enemy with no known turn count.</param>
    private static JsonObject Threat(MatchUnit other, double? turnsToReachMe, bool immediate, string fallback)
    {
        string severity = immediate ? "critical" : turnsToReachMe is { } turns && turns <= 2 ? "moderate" : "low";
        string name = StoredText.Of(other.Id);
        return new JsonObject
        {
            ["description"] = turnsToReachMe is { } reach
                ? $"{name} ({StoredText.Of(other.Type)}) can reach your hex in {Count(reach)} turns"
                : $"{name} ({StoredText.Of(other.Type)}) {fallback}",
            ["severity"] = severity,
            ["sourceUnit"] = name,
        };
    }

    /// <summary>Writes a row of what the unit can attack.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the field order of the reference.</para>
    /// <para>When to use: By the scans.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The enemy.</param>
    /// <param name="attackType">One of melee, ranged or none.</param>
    /// <param name="reason">The text for none, otherwise empty.</param>
    private static JsonObject Attack(MatchUnit other, string attackType, string reason) => new()
    {
        ["unitId"] = StoredText.Of(other.Id),
        ["attackType"] = attackType,
        ["reason"] = reason,
    };

    /// <summary>The rows that a scan collects.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the four lists of the answer while the units are looked at.</para>
    /// <para>When to use: Inside this tool.</para>
    /// <para>Expected outcome: Empty lists that the scans fill.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Scan
    {
        /// <summary>The nearby enemies.</summary>
        /// <remarks>
        /// <para>Purpose: Rows to sort by distance.</para>
        /// <para>When to use: Read after the scan.</para>
        /// <para>Expected outcome: A list.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<Near> Enemies { get; } = [];

        /// <summary>The nearby friends.</summary>
        /// <remarks>
        /// <para>Purpose: Rows to sort by distance.</para>
        /// <para>When to use: Read after the scan.</para>
        /// <para>Expected outcome: A list.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<Near> Friendlies { get; } = [];

        /// <summary>The threats.</summary>
        /// <remarks>
        /// <para>Purpose: One entry for each enemy, in scan order.</para>
        /// <para>When to use: Read after the scan.</para>
        /// <para>Expected outcome: A list.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<JsonObject> Threats { get; } = [];

        /// <summary>What the unit can attack.</summary>
        /// <remarks>
        /// <para>Purpose: One entry for each enemy that matters, in scan order.</para>
        /// <para>When to use: Read after the scan.</para>
        /// <para>Expected outcome: A list.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<JsonObject> Attacks { get; } = [];
    }
}
