using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The routing tools of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalPathfinding.ts</c> and the battle branches of <c>executePathfinding</c>: <c>plan_route</c> and <c>check_distance</c> use the battle's march planner, so they never disagree with what a move order would do.</para>
/// <para>When to use: When a battle consultation calls plan_route or check_distance.</para>
/// <para>Expected outcome: The answer object, with cells written as the battle's two-character codes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRouteTool
{
    /// <summary>The refusal for a missing or unreadable destination.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: When plan_route has no destination code.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NeedsDestination = "plan_route requires destination as a two-character briefing hex code from the operational map (see Available Tools schema); arguments are decoded before routing.";

    /// <summary>Answers a plan_route call in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Plans a land or naval march and truncates it to the first leg, as a Ready march does. Enemy-occupied cells are avoided unless the model asks otherwise or there is no other way.</para>
    /// <para>When to use: When a battle consultation calls plan_route.</para>
    /// <para>Expected outcome: The route as an answer object, or the reference's refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="view">The battle view</param>
    public static JsonObject PlanRoute(JsonNode? arguments, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Answering a plan_route call in battle {0}", view.Battle.Id);
        if (ToolArguments.Text(arguments, "unitId") is not { } unitText)
        {
            return ToolArguments.Error("plan_route requires unitId (string)");
        }

        SubUnit? sub = view.Find(unitText);
        if (sub?.Type == UnitType.Air)
        {
            return ToolArguments.Error("In a battle, an air unit ferries one hop between intact airport cells. plan_route returns an airport chain only on the strategic map.");
        }

        if (sub?.Type == UnitType.Missile)
        {
            return ToolArguments.Error("Missiles cannot move.");
        }

        HexCell? destination = ToolArguments.Text(arguments, "destination") is { } code ? view.Area.TryCell(code) : null;
        if (destination is not { } target)
        {
            return ToolArguments.Error(NeedsDestination);
        }

        if (sub is null)
        {
            return ToolArguments.Error($"Unit not found: {unitText}");
        }

        bool avoid = !(ToolArguments.Find(arguments, "options") is JsonObject options && options.TryGetPropertyValue("avoidEnemies", out JsonNode? flag) && flag is JsonValue value && value.GetValueKind() == JsonValueKind.False);
        return Route(view, sub, target, avoid);
    }

    /// <summary>Plans one march and writes the answer.</summary>
    /// <remarks>
    /// <para>Purpose: The body of the reference's <c>executeTacticalPlanRoute</c>.</para>
    /// <para>When to use: By <see cref="PlanRoute"/> once the unit and the destination are known.</para>
    /// <para>Expected outcome: The route or the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="sub">The sub-unit that marches</param>
    /// <param name="destination">The destination cell</param>
    /// <param name="avoid">Whether to route around enemy-occupied cells</param>
    private static JsonObject Route(BattleView view, SubUnit sub, HexCell destination, bool avoid)
    {
        BattleContext context = view.Context;
        Battle battle = context.Battle;
        if (sub.EmbarkedOn is not null)
        {
            return ToolArguments.Error("Unit is embarked cargo and cannot plan_route until disembarked; issue disembark (or explicit_move) to clear cargo and march.");
        }

        HexCell origin = sub.Cell;
        if (!view.Area.Contains(origin) || !view.Area.Contains(destination))
        {
            return ToolArguments.Error("Origin or destination is outside the tactical battle footprint.");
        }

        MarchSet marchSet = MarchSet.ForMover(battle, context.Cells, sub.Owner, origin);
        List<string> warnings = [];
        MoverFacts facts = context.FactsOf(sub);
        TacticalMovementCategory? bonus = MarchBudgets.TerrainBonusCategory(battle, sub, sub.Type, facts.Birth);
        if (sub.Type == UnitType.Naval)
        {
            (HexCell cell, bool redirected) = NavalDestination(view, sub, destination, bonus);
            if (redirected)
            {
                destination = cell;
                warnings.Add("Naval destination redirected to nearest water/coastal/seaport hex in the tactical footprint.");
            }
        }

        if (MarchSet.BlockedByFortification(battle, destination, sub.Owner))
        {
            return ToolArguments.Error(FerryAirportRules.FortifiedCellBlocked);
        }

        if (origin == destination)
        {
            warnings.Add("Destination resolves to the unit's current hex at map resolution; choose a more distant coordinate to move.");
            return new JsonObject
            {
                ["status"] = "ok",
                ["unitId"] = sub.Id.ToString(),
                ["unitType"] = TypeName(sub.Type),
                ["hexDistance"] = 0,
                ["turnsRequired"] = 0,
                ["path"] = new JsonArray(),
                ["warnings"] = Strings(warnings),
                ["error"] = null,
                ["orderToHexCode"] = view.Area.TryCode(origin),
            };
        }

        MarchQuery full = MovementOutcomes.QueryOf(context, sub, sub.Type, avoid ? AvoidingSet(view, sub, marchSet, destination) : marchSet, destination);
        int budget = (int)full.Budget;
        MarchPlan plan = view.Cache.Plan(battle, context.Terrain, full);
        if (!plan.Reachable && avoid)
        {
            plan = view.Cache.Plan(battle, context.Terrain, full with { Set = marchSet });
            if (plan.Reachable)
            {
                warnings.Add("Route passes through enemy-occupied hexes - avoidance was not possible.");
            }
        }

        if (!plan.Reachable && EnterCosts.IsLand(sub.Type) && budget >= 1 && MovementOutcomes.BestEffort(battle, context.Terrain, view.Cache, full with { Set = marchSet }) is { } effort)
        {
            plan = effort;
            warnings.Add("Full destination had no continuous path; orderToHexCode is a one-step approach toward that hex (same best-effort as Ready).");
        }

        if (!plan.Reachable || plan.Path is not { Length: >= 2 } path)
        {
            GameLog.Debug("No battle route for {0}", sub.Id);
            return ToolArguments.Error("No path exists - destination is impassable for this unit type or unreachable under tactical terrain rules.");
        }

        int firstIndex = Math.Max(1, path.IndexOf(plan.StopCell));
        ImmutableArray<HexCell> firstLeg = [.. path.Take(firstIndex + 1)];
        string endCode = view.Area.TryCode(plan.StopCell) ?? string.Empty;
        return new JsonObject
        {
            ["status"] = "ok",
            ["unitId"] = sub.Id.ToString(),
            ["unitType"] = TypeName(sub.Type),
            ["hexDistance"] = path.Length - 1,
            ["turnsRequired"] = BattleMarch.TurnsRequired(plan.TotalCost, budget, path.Length),
            ["path"] = new JsonArray(new JsonObject
            {
                ["turn"] = 1,
                ["movementSpent"] = Math.Min(budget, plan.TotalCost),
                ["movementBudget"] = budget,
                ["hexCodes"] = new JsonArray([.. firstLeg.Select(cell => (JsonNode)JsonValue.Create(view.Area.TryCode(cell) ?? string.Empty))]),
                ["endHexCode"] = endCode,
            }),
            ["warnings"] = Strings(warnings),
            ["error"] = null,
            ["reachable"] = plan.ReachableThisTurn,
            ["orderToHexCode"] = endCode,
        };
    }

    /// <summary>Builds the cells an enemy-avoiding route may use.</summary>
    /// <remarks>
    /// <para>Purpose: Removes the cells that other sides' units stand on, keeping the origin and the destination. Cargo aboard a ship does not count as standing.</para>
    /// <para>When to use: Before the first planning attempt when the model asks for avoidance, which is the default.</para>
    /// <para>Expected outcome: A subset of the march set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="sub">The mover</param>
    /// <param name="marchSet">The mover's march set</param>
    /// <param name="destination">The destination</param>
    private static MarchSet AvoidingSet(BattleView view, SubUnit sub, MarchSet marchSet, HexCell destination)
    {
        HashSet<HexCell> enemies = [.. view.Battle.SubUnits.Where(other => other.Owner != sub.Owner && other.EmbarkedOn is null).Select(other => other.Cell)];
        return new MarchSet(marchSet.Cells.Where(cell => cell == sub.Cell || cell == destination || !enemies.Contains(cell)));
    }

    /// <summary>Resolves the destination of a naval march.</summary>
    /// <remarks>
    /// <para>Purpose: A naval unit cannot end on most land cells, so a land destination moves to the nearest navigable cell. A ship born on wetlands may stop on a wetlands cell through the terrain bonus, so that destination stays.</para>
    /// <para>When to use: Before planning a naval march in either routing tool.</para>
    /// <para>Expected outcome: The given cell when a ship can enter or stop on it, otherwise the nearest navigable cell of the battle with the redirect flag set. The given cell when no navigable cell exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="mover">The ship, or a stand-in for one</param>
    /// <param name="destination">The requested cell</param>
    /// <param name="bonus">The terrain bonus category of the mover</param>
    internal static (HexCell Cell, bool Redirected) NavalDestination(BattleView view, SubUnit mover, HexCell destination, TacticalMovementCategory? bonus)
    {
        TacticalTerrain terrain = view.Context.Terrain;
        var marching = new MarchStepContext(terrain, UnitType.Naval, new MarchSet(view.Context.Cells), new MarchEnds(mover.Cell, destination), MarchWeather.None, bonus);
        if (EnterCosts.NavalNavigable(terrain, destination) || MarchStepCost.AllowsTerrainBonusStop(marching, destination))
        {
            return (destination, false);
        }

        HexCell? best = null;
        int bestDistance = int.MaxValue;
        foreach (HexCell cell in view.Context.Cells)
        {
            if (!EnterCosts.NavalNavigable(terrain, cell))
            {
                continue;
            }

            if (HexRange.Distance(cell, destination) is { } distance && distance < bestDistance)
            {
                bestDistance = distance;
                best = cell;
            }
        }

        return best is { } water ? (water, true) : (destination, false);
    }

    /// <summary>Answers a check_distance call in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the step count and the beats a march needs, from the march cost and the beat's budget. The weather tags and the birth terrain are those of the sub-unit of that type on the start cell, the caller's own first.</para>
    /// <para>When to use: When a battle consultation calls check_distance.</para>
    /// <para>Expected outcome: The answer object. Air and missiles are unreachable with zero distances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="view">The battle view</param>
    public static JsonObject CheckDistance(JsonNode? arguments, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Answering a check_distance call in battle {0}", view.Battle.Id);
        HexCell? from = Cell(arguments, "from", view);
        HexCell? to = Cell(arguments, "to", view);
        if (from is null || to is null || ToolArguments.Text(arguments, "unitType") is not { } typeText)
        {
            return ToolArguments.Error("check_distance requires from, to, and unitType. from and to must each be a two-character briefing hex code (decoded to map cells before this tool runs).");
        }

        HexCell origin = from.Value;
        HexCell goal = to.Value;
        UnitType? type = Enum.GetValues<UnitType>().Cast<UnitType?>().FirstOrDefault(candidate => string.Equals(candidate?.ToString().ToLowerInvariant(), typeText, StringComparison.Ordinal));
        if (type is not { } unitType || unitType is UnitType.Air or UnitType.Missile)
        {
            return Answer(view, origin, goal, 0, 0, false);
        }

        SubUnit? occupant = view.Battle.SubUnits.Where(unit => unit.Cell == origin && unit.Type == unitType).OrderByDescending(unit => unit.Owner == view.Own).FirstOrDefault();
        // With no occupant the mover is a stand-in whose parent must not exist, because the context falls back to the origin of the match unit with that ID, and the reference gives such a mover no origin and no weather tags.
        var mover = new SubUnit(occupant?.Id ?? new SubUnitId(new UnitId(new SideCode(SeatKind.Human, 1), unitType, int.MaxValue), 1), view.Own, unitType, origin) { Origin = occupant?.Origin };
        HexCell resolved = unitType == UnitType.Naval
            ? NavalDestination(view, mover, goal, MarchBudgets.TerrainBonusCategory(view.Battle, mover, unitType, view.Context.FactsOf(mover).Birth)).Cell
            : goal;
        if (origin == resolved)
        {
            return Answer(view, origin, resolved, 0, 0, true);
        }

        MarchEstimate estimate = BattleMarch.Estimate(view, mover, resolved);
        return Answer(view, origin, resolved, estimate.PathStepCount, estimate.EstimatedBeats, estimate.Reachable);
    }

    /// <summary>Reads a cell argument.</summary>
    /// <remarks>
    /// <para>Purpose: A cell must be a code of the battle.</para>
    /// <para>When to use: For from and to.</para>
    /// <para>Expected outcome: The cell, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="key">The argument's name</param>
    /// <param name="view">The battle view</param>
    private static HexCell? Cell(JsonNode? arguments, string key, BattleView view) => ToolArguments.Text(arguments, key) is { } code ? view.Area.TryCell(code) : null;

    /// <summary>Writes a check_distance answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reference's field order.</para>
    /// <para>When to use: By <see cref="CheckDistance"/>.</para>
    /// <para>Expected outcome: The answer object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="from">The start cell</param>
    /// <param name="to">The end cell</param>
    /// <param name="distance">The step count</param>
    /// <param name="beats">The beats</param>
    /// <param name="reachable">Whether a path exists</param>
    private static JsonObject Answer(BattleView view, HexCell from, HexCell to, int distance, int beats, bool reachable) => new()
    {
        ["status"] = "ok",
        ["hexDistance"] = distance,
        ["estimatedTurns"] = beats,
        ["reachable"] = reachable,
        ["fromHexCode"] = view.Area.TryCode(from),
        ["toHexCode"] = view.Area.TryCode(to),
    };

    /// <summary>Names a unit type as the reference writes it.</summary>
    /// <remarks>
    /// <para>Purpose: The answers print the type in lower case.</para>
    /// <para>When to use: For the unitType field.</para>
    /// <para>Expected outcome: The lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type</param>
    private static string TypeName(UnitType type) => type.ToString().ToLowerInvariant();

    /// <summary>Writes a list of texts as a JSON array.</summary>
    /// <remarks>
    /// <para>Purpose: Warnings are a list of sentences.</para>
    /// <para>When to use: For the warnings field.</para>
    /// <para>Expected outcome: An array of strings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="texts">The sentences</param>
    private static JsonArray Strings(IEnumerable<string> texts) => new([.. texts.Select(text => (JsonNode)JsonValue.Create(text))]);
}
