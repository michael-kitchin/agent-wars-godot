using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The plan_route tool.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>executePathfinding</c> and <c>pathfindingPlanRouteHelpers.ts</c>, strategic mode. It shows a commander the turns a march or a voyage would take, and the ferry chain of an air unit.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: The reference's answer, with hexes written as codes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RouteTool
{
    /// <summary>The message of a call without a usable destination.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NeedsDestination = "plan_route requires destination as a two-character briefing hex code from the operational map (see Available Tools schema); arguments are decoded before routing.";

    /// <summary>The number of other hexes suggested when a unit is already at its destination.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists six.</para>
    /// <para>When to use: By <see cref="AlreadyThere"/>.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int SuggestedCount = 6;

    /// <summary>Answers a call of plan_route.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the unit, then the destination, then the route, in the reference's order.</para>
    /// <para>When to use: For each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer or error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a plan_route call");
        if (ToolArguments.Text(arguments, "unitId") is not { } unitText)
        {
            return ToolArguments.Error("plan_route requires unitId (string)");
        }

        CommanderView view = workspace.View;
        MatchUnit? unit = view.Units.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString(), unitText, StringComparison.Ordinal));
        HexCell? destination = ToolArguments.Text(arguments, "destination") is { } code && ToolHexCodes.HasCodeShape(code) ? view.Codes.TryCell(code) : null;
        if (unit?.Type == UnitType.Air)
        {
            return destination is { } airDestination ? Ferry(workspace, unit, airDestination) : ToolArguments.Error(NeedsDestination);
        }

        if (unit?.Type == UnitType.Missile)
        {
            return ToolArguments.Error("Missiles cannot move.");
        }

        return destination is not { } target
            ? ToolArguments.Error(NeedsDestination)
            : Route(workspace, unitText, unit, target, ToolArguments.Find(arguments, "options") as JsonObject);
    }

    /// <summary>Answers for an air unit with the chain of airports it would hop along.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from the air branch of <c>executePathfinding</c>. The destination is judged by what the seat knows, as the order check does, so an airport out of sight that was destroyed is never reported as destroyed (the reference read the true state).</para>
    /// <para>When to use: By <see cref="Run"/> for an air unit.</para>
    /// <para>Expected outcome: The hop count, the airports and the first stop, or the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unit">The air unit.</param>
    /// <param name="destination">The airport.</param>
    private static JsonObject Ferry(ConsultWorkspace workspace, MatchUnit unit, HexCell destination)
    {
        FerryRoute route = FerryRoutes.Find(workspace.Map, workspace.View.State, unit, destination, workspace.View.Perspective);
        if (!route.Reachable)
        {
            return ToolArguments.Error(route.Reason ?? string.Empty);
        }

        return new JsonObject
        {
            ["status"] = "ok",
            ["hopCount"] = Math.Max(0, route.Path.Length - 1),
            ["airportHexCodes"] = new JsonArray([.. route.Path.Select(cell => (JsonNode)JsonValue.Create(workspace.View.Codes.Code(cell)))]),
            ["orderToHexCode"] = workspace.View.Codes.Code(destination),
        };
    }

    /// <summary>Plans the march or voyage of a land or naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>executePlanRouteWithSession</c>. Units the commander cannot see are not found.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The route's turns, or the reference's error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unitText">The unit ID the call named.</param>
    /// <param name="unit">The unit, or null when it is not in the view.</param>
    /// <param name="destination">The destination hex.</param>
    /// <param name="options">The options object, or null.</param>
    private static JsonObject Route(ConsultWorkspace workspace, string unitText, MatchUnit? unit, HexCell destination, JsonObject? options)
    {
        CommanderView view = workspace.View;
        if (unit is null || !workspace.Map.Hexes.ContainsKey(unit.Cell))
        {
            return ToolArguments.Error($"Unit not found: {unitText}");
        }

        bool avoid = !(options is not null && options.TryGetPropertyValue("avoidEnemies", out JsonNode? flag) && flag is JsonValue value && value.GetValueKind() == JsonValueKind.False);
        var ground = new MovementGround(workspace.Map, view.Perspective.KnownDamage());
        MovementPace pace = MovementPace.Of(workspace.Map, view.State);
        ImmutableHashSet<HexCell> enemies = avoid ? [.. view.Units.Where(other => other.Owner != unit.Owner).Select(other => other.Cell)] : [];
        int range = pace.RangeOf(unit);
        RouteRequest request = new(unit.Type, unit.Cell, destination) { Range = range, Avoided = enemies };
        RouteResult planned = RoutePlanner.Plan(ground, request);
        if (planned.Route is not { } route)
        {
            return ToolArguments.Error(planned.Problem ?? string.Empty);
        }

        string type = unit.Type.ToString().ToLowerInvariant();
        if (unit.Cell == route.Destination)
        {
            return AlreadyThere(view, ground, unit, type, route, enemies.Remove(unit.Cell));
        }

        int firstBudget = unit.Type == UnitType.Naval && NavalMovement.IsLandSeaport(ground, unit.Cell) ? 1 : range;
        return Success(view, unit, type, route, range, firstBudget, options is not null && options.TryGetPropertyValue("maxTurns", out JsonNode? limit) ? limit : null);
    }

    /// <summary>Writes the answer for a unit that is already where the route ends.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>buildAlreadyAtDestinationResult</c>. It suggests up to six other hexes the unit could reach, in cell order.</para>
    /// <para>When to use: By <see cref="Route"/>.</para>
    /// <para>Expected outcome: An answer with no turns and, when there are any, the suggestions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="ground">The movement ground.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="type">The unit type's name.</param>
    /// <param name="route">The empty route.</param>
    /// <param name="blocked">The hexes held by units the route avoids.</param>
    private static JsonObject AlreadyThere(CommanderView view, MovementGround ground, MatchUnit unit, string type, Route route, ImmutableHashSet<HexCell> blocked)
    {
        ImmutableArray<HexCell> reach = RouteSearch.ReachableCells(ground, unit.Cell, unit.Type == UnitType.Naval, unit.Type == UnitType.Armor, blocked.Remove(route.Destination));
        string[] suggested = [.. reach.Where(cell => cell != unit.Cell).Order().Take(SuggestedCount).Select(view.Codes.Code)];
        JsonObject answer = new()
        {
            ["status"] = "ok",
            ["unitId"] = unit.Id.ToString(),
            ["unitType"] = type,
            ["hexDistance"] = 0,
            ["turnsRequired"] = 0,
            ["path"] = new JsonArray(),
            ["warnings"] = Warnings(route.Warnings),
            ["orderToHexCode"] = view.Codes.Code(unit.Cell),
        };
        if (suggested.Length > 0)
        {
            answer["suggestedDestinationHexCodes"] = new JsonArray([.. suggested.Select(code => (JsonNode)JsonValue.Create(code))]);
        }

        return answer;
    }

    /// <summary>Writes the answer for a route with turns.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>buildPlanRouteSuccessResult</c>. A <c>maxTurns</c> option cuts the route after that many turns, adds a warning and marks the destination unreached.</para>
    /// <para>When to use: By <see cref="Route"/>.</para>
    /// <para>Expected outcome: The answer with one entry for each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="type">The unit type's name.</param>
    /// <param name="route">The route.</param>
    /// <param name="range">The steps of each turn.</param>
    /// <param name="firstBudget">The steps of the first turn.</param>
    /// <param name="maxTurns">The <c>maxTurns</c> option as the model wrote it, or null.</param>
    private static JsonObject Success(CommanderView view, MatchUnit unit, string type, Route route, int range, int firstBudget, JsonNode? maxTurns)
    {
        List<string> warnings = [.. route.Warnings];
        ImmutableArray<ImmutableArray<HexCell>> segments = route.Segments;
        int turns = segments.Length;
        double? limit = maxTurns is null ? null : JsNumber(maxTurns);
        bool truncated = limit is { } cap && turns > cap;
        if (truncated)
        {
            warnings.Add($"Route truncated at maxTurns limit - destination not reached in {JsText(maxTurns)} turns");
            segments = limit <= 0 ? [] : [.. segments.Take((int)Math.Min(Math.Floor(limit ?? 0), int.MaxValue))];
        }

        JsonArray path = [];
        int hops = 0;
        for (int index = 0; index < segments.Length; index++)
        {
            ImmutableArray<HexCell> segment = segments[index];
            hops += segment.Length - 1;
            path.Add(new JsonObject
            {
                ["turn"] = index + 1,
                ["movementSpent"] = segment.Length - 1,
                ["movementBudget"] = index == 0 ? firstBudget : range,
                ["hexCodes"] = new JsonArray([.. segment.Select(cell => (JsonNode)JsonValue.Create(view.Codes.Code(cell)))]),
                ["endHexCode"] = view.Codes.Code(segment[^1]),
            });
        }

        JsonObject answer = new()
        {
            ["status"] = "ok",
            ["unitId"] = unit.Id.ToString(),
            ["unitType"] = type,
            ["hexDistance"] = truncated ? hops : route.Cells.Length - 1,
            ["turnsRequired"] = truncated ? maxTurns?.DeepClone() : turns,
            ["path"] = path,
            ["warnings"] = Warnings([.. warnings]),
            ["error"] = null,
        };
        if (truncated)
        {
            answer["reachable"] = false;
        }

        answer["orderToHexCode"] = view.Codes.Code(segments.IsEmpty ? unit.Cell : segments[0][^1]);
        return answer;
    }

    /// <summary>Writes warnings as a JSON array.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the answer builders short.</para>
    /// <para>When to use: By the answer builders.</para>
    /// <para>Expected outcome: An array of strings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="warnings">The warning texts.</param>
    private static JsonArray Warnings(IEnumerable<string> warnings) => new([.. warnings.Select(text => (JsonNode)JsonValue.Create(text))]);

    /// <summary>Reads a JSON value as JavaScript's <c>Number()</c> would.</summary>
    /// <remarks>
    /// <para>Purpose: The reference compares the number of turns with the option as it came, so a text such as "2" works as a number.</para>
    /// <para>When to use: For the <c>maxTurns</c> option.</para>
    /// <para>Expected outcome: The number, or null when the value is not one (the comparison is then false).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The value.</param>
    private static double? JsNumber(JsonNode node) => node is JsonValue value
        ? value.GetValueKind() switch
        {
            JsonValueKind.Number => value.TryGetValue(out double number) ? number : null,
            JsonValueKind.String when value.TryGetValue(out string? text) => ReferenceNumbers.FromText(text) is var parsed && double.IsNaN(parsed) ? null : parsed,
            JsonValueKind.True => 1,
            JsonValueKind.False => 0,
            _ => null,
        }
        : null;

    /// <summary>Writes a JSON value the way JavaScript joins it into text.</summary>
    /// <remarks>
    /// <para>Purpose: The truncation warning names the limit as the model wrote it.</para>
    /// <para>When to use: By <see cref="Success"/>.</para>
    /// <para>Expected outcome: The text of a number without a trailing zero, or a string unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The value.</param>
    private static string JsText(JsonNode? node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.String && value.TryGetValue(out string? text)
        ? text
        : node is JsonValue number && number.TryGetValue(out double amount) ? ReferenceNumbers.ToText(amount) : node?.ToJsonString() ?? string.Empty;
}
