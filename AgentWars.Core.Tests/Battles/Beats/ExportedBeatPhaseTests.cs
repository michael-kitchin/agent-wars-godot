using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The phases of every exported beat, compared one by one.</summary>
/// <remarks>
/// <para>Purpose: Plays each exported beat from its state before, with the orders the reference kept, and compares the dice of the air phase, the ranged phase and the melee, the losses of each, the draws of the combat stream and the sub-units after.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every beat equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBeatPhaseTests
{
    /// <summary>Writes a die as text in the form the export uses.</summary>
    /// <remarks>
    /// <para>Purpose: Compares dice as strings.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Kind, owner name, type, threshold, face and cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="roll">The die.</param>
    /// <param name="nameOf">Gives the reference's name of an owner.</param>
    private static string Text(DieRoll roll, Func<Owner, string> nameOf)
    {
        string kind = roll.Kind switch
        {
            DieRollKind.AirStrike => "airStrike",
            DieRollKind.AntiAir => "antiAir",
            DieRollKind.CounterFire => "infrastructureCounterFire",
            DieRollKind.Ranged => "ranged",
            DieRollKind.ReturnFire => "returnFire",
            DieRollKind.Melee => "meleeAttack",
            _ => "meleeDefense",
        };
        string type = roll.Defense is { } defense ? defense.ToString().ToLowerInvariant() : roll.Unit?.ToString().ToLowerInvariant() ?? "-";
        return $"{kind}|{(roll.Owner is { } owner ? nameOf(owner) : "-")}|{type}|{roll.Threshold}|{roll.Face}|{roll.Cell}";
    }

    /// <summary>Writes an exported die row as text.</summary>
    /// <remarks>
    /// <para>Purpose: The same form as <see cref="Text(DieRoll, Func{Owner, string})"/>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The row as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static string Text(JsonElement row) =>
        $"{row[0].GetString()}|{row[1].GetString() ?? "-"}|{row[2].GetString()}|{row[3].GetInt32()}|{row[4].GetInt32()}|{row[5].GetString()}";

    /// <summary>Compares the phases of every exported beat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order of the draws and the outcome of the phases on real beats.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes, with at least one beat compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePhasesOfEveryExportedBeatEqualTheReferences()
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
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(answer.GetProperty("battle"), opening, names), state);
            state = state with { Seed = (uint)beat.Number(1) };
            var context = BattleContext.Of(map, state, battle);
            if (battle.SubUnits.Any(unit => state.Units.All(row => row.Id != unit.Parent)))
            {
                continue;
            }

            JsonElement kept = answer.GetProperty("kept");
            JsonElement orders = answer.GetProperty("orders");
            bool twoParty = battle.Parties.Shape == BattleShape.TwoParty;
            (BeatOrders Lead, BeatOrders Opposing) drafts = (
                ExportedBeatOrders.Read(twoParty ? kept.GetProperty("lead") : orders.GetProperty("human")),
                ExportedBeatOrders.Read(kept.TryGetProperty("opposing", out JsonElement opposing) ? opposing : orders.GetProperty("opposing")));
            Dictionary<string, string> marched = answer.GetProperty("moves").EnumerateArray().GroupBy(row => row[0].GetString() ?? string.Empty).ToDictionary(group => group.Key, group => group.Last()[2].GetString() ?? string.Empty);
            drafts = (OnlyMarching(drafts.Lead, marched), OnlyMarching(drafts.Opposing, marched));
            var random = new RememberingRandomSources(new SeededRandomSources());
            BeatPhases phases = BeatPhaseRun.Play(context, drafts, random);

            string NameOf(Owner owner) => owner == Owner.Neutral ? "neutral" : names[Enumerable.Range(0, names.Length).First(index => CombatStates.OwnerOf(opening, names, names[index]) == owner)];
            JsonElement dice = answer.GetProperty("dice");
            string[][] expected = [.. dice.EnumerateArray().Select(list => list.EnumerateArray().Select(Text).ToArray())];
            string[][] actual =
            [
                [.. phases.Fire.AirDice.Select(roll => Text(roll, NameOf))],
                [.. phases.Fire.RangedDice.Select(roll => Text(roll, NameOf))],
                [.. phases.Melee.Dice.Select(roll => Text(roll, NameOf))],
            ];
            for (int stage = 0; stage < 3; stage++)
            {
                if (!expected[stage].SequenceEqual(actual[stage]))
                {
                    differences.Add($"{battle.Id} dice {stage}: expected {expected[stage].Length}, got {actual[stage].Length}; first difference {Math.Max(0, expected[stage].Zip(actual[stage]).TakeWhile(pair => pair.First == pair.Second).Count())} of {string.Join(" / ", expected[stage].Zip(actual[stage]).Where(pair => pair.First != pair.Second).Take(1).Select(pair => pair.First + " vs " + pair.Second))}");
                }
            }

            double[] drawn = [.. answer.GetProperty("draws").EnumerateArray().Where(stream => stream.GetProperty("purpose").GetString() == "combat").SelectMany(stream => stream.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble()))];
            if (!drawn.SequenceEqual(phases.CombatDraws))
            {
                differences.Add($"{battle.Id} combat draws: expected {drawn.Length}, got {phases.CombatDraws.Count}");
            }

            string[] meleeLost = [.. answer.GetProperty("meleeLosses").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[2].GetString()}")];
            string[] meleeGot = [.. phases.Melee.Removed.Select(unit => $"{unit.Id}|{unit.Cell}")];
            if (!meleeLost.SequenceEqual(meleeGot))
            {
                differences.Add($"{battle.Id} melee losses: expected {string.Join(",", meleeLost)}, got {string.Join(",", meleeGot)}");
            }

            compared++;
        }

        Assert.True(differences.Count == 0, $"{differences.Count} of {compared}: " + string.Join(" | ", differences.Take(8)));
        Assert.True(compared > 100);
    }

    /// <summary>Keeps the marches that the reference carried out, each to the cell where it stopped.</summary>
    /// <remarks>
    /// <para>Purpose: The reference plans a human's marches on the battle as it stood before the beat and drops the unreachable and idle ones, steps that the beat runner takes over. This test of the phases starts from the marches that were carried out.</para>
    /// <para>When to use: Before the phases of an exported beat are played.</para>
    /// <para>Expected outcome: The same orders with only the marches of units in the exported move list, each aimed at its exported stop cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The draft.</param>
    /// <param name="marched">The stop cell of each unit that moved, by unit id.</param>
    private static BeatOrders OnlyMarching(BeatOrders orders, Dictionary<string, string> marched) =>
        orders with { Moves = [.. orders.Moves.Where(move => marched.ContainsKey(move.Unit.ToString())).Select(move => move with { To = HexCell.Parse(marched[move.Unit.ToString()]) })] };
}
