using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The march order checks against the outcomes the reference exported.</summary>
/// <remarks>
/// <para>Purpose: Compares the verdict, the cell where the unit stops and the refusal reason of every exported march order with the port's.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every exported case equals the port's outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedMovementOutcomeTests
{
    /// <summary>Checks every exported march order and compares its outcome.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order checks, in the reference's order, on the real battles of the exported matches.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes, and every case was compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedMarchOrderHasThePortsOutcome()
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
            BattleContext context = BattleContext.Of(map, before, battle);

            MovementOutcome outcome = MovementOutcomes.ForSide(context, new MarchPlanCache(), unit.Owner, new BeatMove(id, HexCell.Parse(move.Text(3))));

            string? difference = Difference(move.Answer.GetProperty("outcome"), outcome, before.IsHuman(unit.Owner)) ?? FirstStopDifference(move, context, unit);
            if (difference is not null)
            {
                differences.Add($"{move.Text(1)} {flags.GetProperty("subUnit")} to {move.Text(3)}: {difference}");
            }

            compared++;
        }

        Assert.True(differences.Count == 0, $"{differences.Count} of {compared}: " + string.Join(" | ", differences.Take(6)));
        Assert.Equal(ExportedBattles.Moves().Count, compared);
    }

    /// <summary>Tells how an outcome differs from the exported one.</summary>
    /// <remarks>
    /// <para>Purpose: Names the first field that differs.</para>
    /// <para>When to use: By the test only.</para>
    /// <para>Expected outcome: Null when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The exported outcome.</param>
    /// <param name="outcome">The port's outcome.</param>
    /// <param name="human">Whether the side that gave the order is a human.</param>
    private static string? Difference(JsonElement expected, MovementOutcome outcome, bool human)
    {
        if (expected.GetProperty("ok").GetBoolean() != outcome.Ok)
        {
            return $"ok {outcome.Ok}";
        }

        if (outcome.Ok)
        {
            return expected.GetProperty("appliedTo").GetString() == outcome.Applied.ToString() ? null : $"applied {outcome.Applied}";
        }

        return expected.GetProperty("reason").GetString() == outcome.Code(human) ? null : $"reason {outcome.Code(human)}";
    }

    /// <summary>Tells how the first stop of a march differs from the exported one.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the stop, whether it is the goal and the cells passed with the exported <c>stop</c>, <c>consumed</c> and <c>prefix</c>.</para>
    /// <para>When to use: By the test only.</para>
    /// <para>Expected outcome: Null when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="move">The exported case.</param>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="unit">The sub-unit that marches.</param>
    private static string? FirstStopDifference(GoldenCase move, BattleContext context, SubUnit unit)
    {
        MoverFacts facts = context.FactsOf(unit);
        UnitType moveType = Enum.Parse<UnitType>(move.Answer.GetProperty("moveType").GetString() ?? string.Empty, true);
        MarchSet set = MarchSet.ForMover(context.Battle, context.Cells, unit.Owner, unit.Cell);
        var query = new MarchQuery { From = unit.Cell, To = HexCell.Parse(move.Text(3)), MoveType = moveType, Budget = move.Answer.GetProperty("budget").GetInt32(), Set = set, Weather = MarchWeather.Of(context.Battle, facts.Tags), Bonus = MarchBudgets.TerrainBonusCategory(context.Battle, unit, moveType, facts.Birth) };

        MarchStop stop = MarchStops.FirstStop(context.Battle, context.Terrain, new MarchPlanCache(), query);

        JsonElement prefix = move.Answer.GetProperty("prefix");
        string[] expected = prefix.ValueKind == JsonValueKind.Array ? [.. prefix.EnumerateArray().Select(item => item.GetString() ?? string.Empty)] : [];
        if (move.Answer.GetProperty("stop").GetString() != stop.Stop.ToString() || move.Answer.GetProperty("consumed").GetBoolean() != stop.ConsumedFullPath)
        {
            return $"stop {stop.Stop}";
        }

        return expected.SequenceEqual((stop.Prefix ?? []).Select(cell => cell.ToString())) ? null : "prefix";
    }
}
