using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The cleaned drafts of every exported beat.</summary>
/// <remarks>
/// <para>Purpose: Proves that dropping the rows a beat cannot carry out leaves the rows the reference kept, in the same order.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every draft of an AI party equals the exported kept draft.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedOpponentDraftTests
{
    /// <summary>Cleans each exported draft and compares it with the kept one.</summary>
    /// <remarks>
    /// <para>Purpose: Starts from the exported draft with the sweep's attacks added, as the reference does before it cleans.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference, and at least fifty drafts compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryDraftKeepsTheRowsTheReferenceKept()
    {
        int compared = 0;
        List<string> differences = [];
        List<string> changes = [];
        foreach (GoldenCase beat in ExportedBattles.Beats())
        {
            JsonElement answer = beat.Answer;
            if (answer.GetProperty("failure").ValueKind != JsonValueKind.Null)
            {
                continue;
            }

            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(answer.GetProperty("battle"), opening, names), state, answer.GetProperty("battle"), map);
            var context = BattleContext.Of(map, state with { Seed = (uint)beat.Number(1) }, battle);
            bool twoParty = battle.Parties.Shape == BattleShape.TwoParty;
            (string Key, Owner Party)[] sides = twoParty ? [("lead", battle.Parties.Lead), ("opposing", battle.Parties.Opposing)] : [("opposing", battle.Parties.Opposing)];
            foreach ((string key, Owner party) in sides)
            {
                JsonElement orders = answer.GetProperty("orders");
                if (!orders.TryGetProperty(key, out JsonElement raw) || raw.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                BeatOrders draft = ExportedBeatOrders.AsElectronUsed(battle.Id.ToString(), answer, key, changes);
                string partyName = answer.GetProperty("battle").GetProperty(key == "lead" ? "leadPartyId" : "opposingPartyId").GetString() ?? string.Empty;
                BeatOrders swept = RangedTargets.WithTempo(context, draft, Fire.ExportedSweepTests.HoldFireOf(before), party, Fire.ExportedSweepTests.SparedOf(before, opening, names, partyName)) ?? draft;

                BeatOrders? got = OpponentDrafts.Sanitize(context, new MarchPlanCache(), swept, party);
                JsonElement keptSide = answer.GetProperty("kept").TryGetProperty(key, out JsonElement found) ? found : default;
                BeatOrders? want = keptSide.ValueKind == JsonValueKind.Object ? ExportedBeatOrders.Read(keptSide) : null;
                compared++;
                if (!Same(want, got))
                {
                    differences.Add($"{battle.Id} {key}: wanted {Describe(want)}, got {Describe(got)}");
                }
            }
        }

        Assert.Equal(163, compared);
        Assert.Equal(ExportedBeatOrders.LostByElectron, changes.Order(StringComparer.Ordinal));
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} drafts differ. First: {string.Join(" | ", differences.Take(3))}");
    }

    /// <summary>Tells whether two drafts hold the same rows in the same order.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each list of rows.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: True when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="want">The exported draft, or null.</param>
    /// <param name="got">The port's draft, or null.</param>
    private static bool Same(BeatOrders? want, BeatOrders? got) => Describe(want) == Describe(got);

    /// <summary>Writes a draft as one line.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a difference be read in the failure text.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: One line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The draft, or null.</param>
    private static string Describe(BeatOrders? orders) => orders is null
        ? "none"
        : $"M[{string.Join(",", orders.Moves.Select(row => row.Unit + ">" + row.To))}] R[{string.Join(",", orders.Ranged.Select(row => row.Unit + ">" + row.Target))}] S[{string.Join(",", orders.Strikes.Select(row => row.Unit + ">" + row.Target))}] D[{string.Join(",", orders.Drops.Select(row => row.Unit + ">" + row.Target))}] F[{string.Join(",", orders.Ferries.Select(row => row.Unit + ">" + row.Destination))}] E[{string.Join(",", orders.Embarks.Select(row => row.Unit + ">" + row.Carrier))}] X{orders.ExitBattle}";
}
