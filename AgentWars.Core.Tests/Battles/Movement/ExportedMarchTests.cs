using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>The march planner against the marches the reference exported.</summary>
/// <remarks>
/// <para>Purpose: Compares the path, the price, the first stop, the failure and the terrain bonus flag of every exported march case with the port's plan.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every exported case equals the port's answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedMarchTests
{
    /// <summary>Plans every exported march and compares the answer.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the planner equals the reference on the real battles of the exported matches.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes, and every case was compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedMarchCaseEqualsThePortsPlan()
    {
        Dictionary<string, GoldenCase> starts = ExportedBattles.Starts()
            .Where(entry => entry.Answer.GetProperty("snapshot").ValueKind == JsonValueKind.Object)
            .ToDictionary(entry => entry.Text(3), StringComparer.Ordinal);
        int compared = 0;
        List<string> differences = [];
        foreach (GoldenCase move in ExportedBattles.Moves())
        {
            JsonElement flags = move.Args[4];
            GoldenCase start = starts[flags.GetProperty("battle").GetString() ?? string.Empty];
            (GameMap map, MatchState opening) = CombatStates.Start(start.Args[0], (uint)start.Number(1));
            Battle battle = ExportedBattleSnapshots.Read(start.Answer.GetProperty("snapshot"), opening);
            SubUnitId id = SubUnitId.TryParse(flags.GetProperty("subUnit").GetString()) ?? throw new InvalidDataException("Bad sub-unit");
            SubUnit unit = battle.SubUnits.First(sub => sub.Id == id);
            MatchState before = CombatStates.With(map, opening, start.Answer.GetProperty("before"));
            var parent = before.Units.First(candidate => candidate.Id == id.Parent);
            ImmutableArray<WeatherState> tags = WeatherRules.TagsFor(map, parent.Origin.StrategicCell);
            UnitType moveType = Enum.Parse<UnitType>(move.Answer.GetProperty("moveType").GetString() ?? string.Empty, true);
            TacticalTerrain terrain = TacticalTerrain.Of(map, battle);
            ImmutableArray<HexCell> footprint = BattleArea.For(map, battle.Hex).Cells;
            // The exporter gives the planner no footprint adjacency, so neighbors come from the march set itself.
            MarchStepContext context = LegalDestinations.ContextFor(battle, terrain, footprint, unit with { Type = moveType }, new MoverFacts(tags, parent.Origin.Terrain)) with { Adjacency = null };
            HexCell from = HexCell.Parse(move.Text(2));
            HexCell to = HexCell.Parse(move.Text(3));
            int budget = move.Answer.GetProperty("budget").GetInt32();

            MarchPlan plan = MarchPlanner.Plan(context with { Ends = new MarchEnds(from, to) }, budget);

            string? difference = Difference(move.Answer, plan);
            if (difference is not null)
            {
                differences.Add($"{move.Text(1)} w{flags.GetProperty("weather")} t{flags.GetProperty("terrainBonus")} f{flags.GetProperty("fortified")} b{budget} {difference}");
            }

            compared++;
        }

        Assert.True(differences.Count == 0, $"{differences.Count} of {compared}: " + string.Join(" | ", differences.Take(8)));
        Assert.Equal(ExportedBattles.Moves().Count, compared);
    }

    /// <summary>Tells how a plan differs from the exported answer.</summary>
    /// <remarks>
    /// <para>Purpose: Names the first field that differs, so a failure says what to look at.</para>
    /// <para>When to use: By the test only.</para>
    /// <para>Expected outcome: Null when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The exported result.</param>
    /// <param name="plan">The port's plan.</param>
    private static string? Difference(JsonElement answer, MarchPlan plan)
    {
        if (answer.GetProperty("reachable").GetBoolean() != plan.Reachable)
        {
            return $"reachable {plan.Reachable}";
        }

        if (answer.GetProperty("reachableThisTurn").GetBoolean() != plan.ReachableThisTurn)
        {
            return $"this turn {plan.ReachableThisTurn}";
        }

        JsonElement cost = answer.GetProperty("cost");
        if (cost.ValueKind == JsonValueKind.Number ? Math.Abs(cost.GetDouble() - plan.TotalCost) > 1e-9 : double.IsFinite(plan.TotalCost))
        {
            return $"cost {plan.TotalCost} expected {cost}";
        }

        JsonElement path = answer.GetProperty("path");
        string[] expectedPath = path.ValueKind == JsonValueKind.Array ? [.. path.EnumerateArray().Select(item => item.GetString() ?? string.Empty)] : [];
        if (!expectedPath.SequenceEqual((plan.Path ?? []).Select(cell => cell.ToString())))
        {
            return $"path {string.Join(',', (plan.Path ?? []).Select(cell => cell.ToString()[^4..]))} expected {path}";
        }

        JsonElement stop = answer.GetProperty("firstStop");
        if (stop.GetProperty("stopH3").GetString() != plan.StopCell.ToString() || stop.GetProperty("consumedFullPath").GetBoolean() != plan.ConsumedFullPath)
        {
            return "first stop";
        }

        string? failure = answer.GetProperty("failure").ValueKind == JsonValueKind.String ? answer.GetProperty("failure").GetString() : null;
        string? mine = plan.Failure switch { null => null, MarchFailure.SameCell => "same_cell", MarchFailure.OutsideFootprint => "outside_footprint", MarchFailure.NoPath => "no_path", _ => "air_no_march" };
        return failure != mine ? $"failure {mine}" : answer.GetProperty("terrainBonus").GetBoolean() != plan.UsesTerrainBonus ? "terrain bonus" : null;
    }
}
