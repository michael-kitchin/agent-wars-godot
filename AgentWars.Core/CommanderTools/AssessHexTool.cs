using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Combat;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Text;

namespace AgentWars.Core.CommanderTools;

/// <summary>The assess_hex tool.</summary>
/// <remarks>
/// <para>Purpose: Ported from <c>executeAssessHex</c>, strategic mode. It describes one hex: terrain, who can enter it, who stands on it, which enemies can hit it and what lies around it.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: The hex, with notes on exposure and chokepoints.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AssessHexTool
{
    /// <summary>The most passable neighbors a hex can have and still be called a chokepoint.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reference's threshold for the chokepoint note in one place.</para>
    /// <para>When to use: Compared with the count of open neighbors after the adjacent terrain is counted.</para>
    /// <para>Expected outcome: 3, so a hex with three or fewer open neighbors gets the note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ChokepointMaxPassableNeighbors = 3;

    /// <summary>Answers a call of assess_hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the hex with the units on it, the enemies within their reach of it and the terrain next to it.</para>
    /// <para>When to use: For each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering an assess_hex call");
        CommanderView view = workspace.View;
        HexCell? chosen = ToolArguments.Text(arguments, "position") is { } code && ToolHexCodes.HasCodeShape(code) ? view.Codes.TryCell(code) : null;
        if (chosen is null)
        {
            return ToolArguments.Error("assess_hex requires position as a briefing hex code (decoded to a map cell before this tool runs).");
        }

        HexCell cell = chosen.Value;
        GameMap map = workspace.Map;
        if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return ToolArguments.Error("Invalid hex position");
        }

        MatchBonuses bonuses = workspace.State.Settings.Bonuses;
        string terrain = TerrainKindNames.Passability(hex.Terrain);
        var ground = new MovementGround(map, view.Perspective.KnownDamage());
        var answer = new JsonObject { ["status"] = "ok", ["error"] = null, ["position"] = view.Codes.Code(cell), ["terrain"] = terrain };
        if (bonuses.Origin != BonusLevel.Off)
        {
            answer["origin"] = map.MajorityAreas.GetValueOrDefault(cell);
        }

        if (bonuses.Weather != BonusLevel.Off)
        {
            answer["weather"] = UnitBonusFields.WeatherName(WeatherRules.StateAt(map, cell, workspace.State.TurnNumber, bonuses.StartMonth));
        }

        JsonArray passable = [];
        if (LandMovement.CanOccupy(ground, cell))
        {
            passable.Add("infantry");
            passable.Add("armor");
        }

        if (terrain is "water" or "coastal")
        {
            passable.Add("naval");
        }

        answer["passableBy"] = passable.Count == 0 ? new JsonArray("none") : passable;
        int fortified = view.Perspective.Explored.Contains(cell) ? Combat.FortificationCombat.FortifiedCount(workspace.State, cell) : 0;
        if (fortified > 0)
        {
            answer["fortifiedCount"] = fortified;
        }

        answer["unitsAtHex"] = new JsonArray([.. view.Units.Where(unit => unit.Cell == cell).Select(unit => (JsonNode)UnitBonusFields.AddStrength(
            new JsonObject
            {
                ["unitId"] = StoredText.Of(unit.Id),
                ["type"] = StoredText.Of(unit.Type),
                ["position"] = view.Codes.Code(unit.Cell),
            },
            unit,
            workspace.State.Settings))]);
        answer["unitsInRange"] = Reach(workspace, cell);
        bool onWater = ToolArguments.Text(arguments, "forUnitType") is { } forType ? string.Equals(forType, "naval", StringComparison.Ordinal) : terrain == "water";
        (int land, int water, int open) = CountNeighbors(map, cell, onWater);
        answer["adjacentTerrain"] = new JsonObject { ["land"] = land, ["water"] = water };
        JsonArray notes = [];
        if (water > 0)
        {
            notes.Add("Adjacent to water - exposed to naval bombardment (range 2)");
        }

        if (open <= ChokepointMaxPassableNeighbors)
        {
            notes.Add($"Chokepoint - only {open} passable adjacent {Counted.Word(open, "hex", "hexes")}");
        }

        answer["strategicNotes"] = notes;
        return answer;
    }

    /// <summary>Lists the enemies that can hit a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts every enemy by how it could reach the hex: in melee on it, or by ranged fire at one or two hexes.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The object with <c>rangedRange1</c>, <c>rangedRange2</c> and <c>meleeRange</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="cell">The hex.</param>
    private static JsonObject Reach(ConsultWorkspace workspace, HexCell cell)
    {
        JsonArray first = [];
        JsonArray second = [];
        JsonArray melee = [];
        foreach (MatchUnit enemy in workspace.View.Units.Where(unit => unit.Owner.Seat != workspace.Seat))
        {
            if (HexRange.Distance(enemy.Cell, cell) is not { } distance)
            {
                continue;
            }

            int range = AssessUnitTool.StrategicRange(enemy.Type);
            var row = new JsonObject
            {
                ["unitId"] = StoredText.Of(enemy.Id),
                ["type"] = StoredText.Of(enemy.Type),
                ["position"] = workspace.View.Codes.Code(enemy.Cell),
                ["hexDistance"] = distance,
                ["confidence"] = "current",
                ["lastSeen"] = workspace.State.TurnNumber,
            };
            UnitBonusFields.AddStrength(row, enemy, workspace.State.Settings);
            if (distance == 0)
            {
                melee.Add(row);
            }
            else if (distance == 1 && range >= 1)
            {
                first.Add(row);
            }
            else if (distance == 2 && range >= 2)
            {
                second.Add(row);
            }
        }

        return new JsonObject { ["rangedRange1"] = first, ["rangedRange2"] = second, ["meleeRange"] = melee };
    }

    /// <summary>Counts the terrain around a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>countNeighborTerrain</c>. Coastal and wetlands hexes count as both land and water.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The land, the water and the passable neighbors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="forWater">True to count passability for ships, otherwise for land units.</param>
    internal static (int Land, int Water, int Open) CountNeighbors(GameMap map, HexCell cell, bool forWater)
    {
        int land = 0;
        int water = 0;
        int open = 0;
        foreach (HexCell neighbor in HexGrid.Disk(cell, 1).Where(candidate => candidate != cell))
        {
            if (!map.Hexes.TryGetValue(neighbor, out StrategicHex? hex))
            {
                continue;
            }

            string terrain = TerrainKindNames.Passability(hex.Terrain);
            switch (terrain)
            {
                case "land":
                    land++;
                    break;
                case "water":
                    water++;
                    break;
                default:
                    land++;
                    water++;
                    break;
            }

            if (forWater ? terrain is "water" or "coastal" : terrain is "land" or "coastal" or "wetlands")
            {
                open++;
            }
        }

        return (land, water, open);
    }
}
