using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The human marches of every exported beat, clipped to their first stop.</summary>
/// <remarks>
/// <para>Purpose: Proves that the commit-time march plan of a human party ends each march on the stop cell the reference applied.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every human march of every exported human beat stops where the reference's did.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedHumanMarchTests
{
    /// <summary>Plans the marches of each human beat and compares the stops.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the applied moves with the exported <c>moves</c> of the human's units. The export lists only units that were alive to move, so a march of a unit that the fire killed first is left out of both.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference, and at least ten beats compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryHumanMarchStopsWhereTheReferenceStopped()
    {
        int compared = 0;
        List<string> differences = [];
        foreach (GoldenCase beat in ExportedBattles.Beats())
        {
            JsonElement answer = beat.Answer;
            if (answer.GetProperty("failure").ValueKind != JsonValueKind.Null || answer.GetProperty("edits").GetArrayLength() > 0)
            {
                continue;
            }

            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(answer.GetProperty("battle"), opening, names), state, answer.GetProperty("battle"), map);
            if (battle.Parties.Shape == BattleShape.TwoParty)
            {
                continue;
            }

            BeatOrders human = ExportedBeatOrders.Read(answer.GetProperty("orders").GetProperty("human"));
            if (human.Moves.IsEmpty)
            {
                continue;
            }

            var context = BattleContext.Of(map, state with { Seed = (uint)beat.Number(1) }, battle);
            HumanMarchPlan plan = HumanMarches.Plan(context, new MarchPlanCache(), battle.Parties.Lead, human.Moves);
            Dictionary<string, string> marched = answer.GetProperty("moves").EnumerateArray().GroupBy(row => row[0].GetString() ?? string.Empty).ToDictionary(group => group.Key, group => group.Last()[2].GetString() ?? string.Empty);
            string[] want = [.. human.Moves.Where(move => marched.ContainsKey(move.Unit.ToString())).Select(move => move.Unit + ">" + marched[move.Unit.ToString()]).Order(StringComparer.Ordinal)];
            string[] got = [.. plan.Applied.Where(move => marched.ContainsKey(move.Unit.ToString())).Select(move => move.Unit + ">" + move.To.ToString()).Order(StringComparer.Ordinal)];
            compared++;
            if (plan.Failure is not null || !want.SequenceEqual(got))
            {
                differences.Add($"{battle.Id}: {plan.Failure ?? "want-only " + string.Join(",", want.Except(got)) + " got-only " + string.Join(",", got.Except(want))}");
            }
        }

        Assert.True(compared >= 10, "Too few beats were compared: " + compared);
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} beats differ. First: {string.Join(" | ", differences.Take(6))}");
    }
}
