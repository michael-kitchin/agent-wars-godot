using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The check_distance tool.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>executeCheckDistance</c>, strategic mode. It measures a march or a voyage between two hexes for a unit type, without avoiding anyone.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: The distance in hexes, the turns it would take and whether the hex can be reached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DistanceTool
{
    /// <summary>Answers a call of check_distance.</summary>
    /// <remarks>
    /// <para>Purpose: A naval call whose destination is land is measured to the nearest water hex. Other types walk the land rules. A unit type with no steps each turn has no finite turn count, which shows as null.</para>
    /// <para>When to use: For each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a check_distance call");
        CommanderView view = workspace.View;
        HexCell? from = Cell(arguments, "from", view.Codes);
        HexCell? to = Cell(arguments, "to", view.Codes);
        if (from is not { } origin || to is not { } target || ToolArguments.Text(arguments, "unitType") is not { } typeText)
        {
            return ToolArguments.Error("check_distance requires from, to, and unitType. from and to must each be a two-character briefing hex code (decoded to map cells before this tool runs).");
        }

        GameMap map = workspace.Map;
        var ground = new MovementGround(map, view.Perspective.KnownDamage());
        bool naval = typeText == "naval";
        UnitType? type = Enum.GetValues<UnitType>().Cast<UnitType?>().FirstOrDefault(candidate => candidate is { } named && string.Equals(named.ToString().ToLowerInvariant(), typeText, StringComparison.Ordinal));
        MatchUnit? occupant = view.Units.Where(unit => unit.Cell == origin && type is not null && unit.Type == type).OrderByDescending(unit => unit.Owner.Seat == view.Seat).FirstOrDefault();
        int budget = type is { } known ? MovementPace.Of(map, view.State).RangeOf(known, origin, occupant?.Origin.StrategicCell) : 1;
        if (naval)
        {
            if (!NavalMovement.CanOccupy(ground, target) && NearestWater(map, target) is { } water)
            {
                target = water;
            }

            ImmutableArray<HexCell> voyage = RouteSearch.OpenNavalPath(ground, origin, target);
            if (voyage.IsEmpty)
            {
                return Answer(view, origin, target, 0, 0, false);
            }

            int steps = Math.Max(0, voyage.Length - 1);
            return Answer(view, origin, target, steps, NavalTurns(steps, budget, NavalMovement.IsLandSeaport(ground, origin)), true);
        }

        ImmutableArray<HexCell> path = RouteSearch.OpenLandPath(ground, origin, target);
        if (path.IsEmpty)
        {
            return Answer(view, origin, target, 0, 0, false);
        }

        int distance = path.Length - 1;
        if (distance <= 0)
        {
            return Answer(view, origin, target, 0, 0, true);
        }

        return Answer(view, origin, target, distance, budget > 0 ? RoutePlanner.TurnEnds(ground, type ?? UnitType.Infantry, path, null, budget).Length : null, true);
    }

    /// <summary>Reads a hex argument that is a code.</summary>
    /// <remarks>
    /// <para>Purpose: The reference decodes only text of the right shape.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The hex, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments.</param>
    /// <param name="key">The argument name.</param>
    /// <param name="codes">The codes of the map.</param>
    private static HexCell? Cell(JsonNode? arguments, string key, MapCodes codes) =>
        ToolArguments.Text(arguments, key) is { } code && ToolHexCodes.HasCodeShape(code) ? codes.TryCell(code) : null;

    /// <summary>Counts the turns of a voyage.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>estimateNavalStrategicTurns</c>. A ship that starts in a land seaport spends its first turn getting out.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: Zero for no steps, otherwise the number of turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The number of steps.</param>
    /// <param name="range">The steps of a turn.</param>
    /// <param name="fromSeaport">True when the ship starts in a land seaport.</param>
    internal static int NavalTurns(int steps, int range, bool fromSeaport)
    {
        if (steps <= 0)
        {
            return 0;
        }

        int budget = Math.Max(1, range);
        return fromSeaport ? 1 + (int)Math.Ceiling((steps - 1) / (double)budget) : (int)Math.Ceiling(steps / (double)budget);
    }

    /// <summary>Finds the water or coastal hex nearest to a hex anywhere on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>nearestWaterHexTo</c>. The first hex in map order wins a tie.</para>
    /// <para>When to use: By <see cref="Run"/> for a ship sent to land.</para>
    /// <para>Expected outcome: The hex, or null when none can be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="reference">The hex to measure from.</param>
    private static HexCell? NearestWater(GameMap map, HexCell reference)
    {
        HexCell? best = null;
        int bestDistance = int.MaxValue;
        foreach ((HexCell cell, StrategicHex hex) in map.Hexes)
        {
            if (hex.Terrain is not (TerrainKind.Water or TerrainKind.Coastal))
            {
                continue;
            }

            if (HexRange.MeasureDistance(reference, cell) is int distance && distance < bestDistance)
            {
                bestDistance = distance;
                best = cell;
            }
        }

        return best;
    }

    /// <summary>Writes the answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reference's key order, with the hexes as codes.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The answer object. A turn count of null is written as null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="from">The first hex.</param>
    /// <param name="to">The last hex.</param>
    /// <param name="distance">The steps.</param>
    /// <param name="turns">The turns, or null for no finite count.</param>
    /// <param name="reachable">Whether the hex can be reached.</param>
    private static JsonObject Answer(CommanderView view, HexCell from, HexCell to, int distance, int? turns, bool reachable) => new()
    {
        ["status"] = "ok",
        ["hexDistance"] = distance,
        ["estimatedTurns"] = turns is { } count ? count : null,
        ["reachable"] = reachable,
        ["fromHexCode"] = view.Codes.Code(from),
        ["toHexCode"] = view.Codes.Code(to),
    };
}
