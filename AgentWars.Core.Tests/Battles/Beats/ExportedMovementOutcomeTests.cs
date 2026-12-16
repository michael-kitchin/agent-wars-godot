using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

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

            string? difference = Difference(move.Answer.GetProperty("outcome"), outcome, before.IsHuman(unit.Owner));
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
}
