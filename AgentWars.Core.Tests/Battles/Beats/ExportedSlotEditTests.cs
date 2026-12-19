using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Applies the exported cargo slot edits with the port's rules and compares each outcome.</summary>
/// <remarks>
/// <para>Purpose: The exporter edits the human's cargo slots before it records a beat, and the beat's own snapshot is taken after the edits. So the other beat tests start from the edited cargo. This one starts from the state that the previous beat of the same battle left, applies each edit, and compares the refusal and the cargo that the reference reports.</para>
/// <para>When to use: Whenever the slot edit rules change.</para>
/// <para>Expected outcome: Every edit that has a recorded earlier beat is compared, and every refusal and every cargo equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedSlotEditTests
{
    /// <summary>The number of beats that hold edits.</summary>
    /// <remarks>
    /// <para>Purpose: The golden file is fixed, so the count is exact.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: 22.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int BeatsWithEdits = 22;

    /// <summary>The number of first edits that have no recorded beat before them.</summary>
    /// <remarks>
    /// <para>Purpose: Names every edit that is left out, and fixes how many.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Fixed by the golden file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ExpectedLeftOut = 21;

    /// <summary>The number of edits that are compared.</summary>
    /// <remarks>
    /// <para>Purpose: The golden file is fixed, so the count is exact.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Fixed by the golden file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ExpectedCompared = 21;

    /// <summary>Compares each exported slot edit with the port's.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the refusal text, the cargo of the carrier and the carrier of each land unit after each edit equal the reference's, from the state of the beat before.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: No difference. Edits of a beat with no recorded earlier beat in its battle are counted and left out, because their starting cargo was never exported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySlotEditEndsAsTheReferenceDid()
    {
        IReadOnlyList<GoldenCase> beats = ExportedBattles.Beats();
        int withEdits = 0;
        int leftOut = 0;
        int compared = 0;
        int refused = 0;
        List<string> differences = [];
        foreach (GoldenCase beat in beats)
        {
            JsonElement edits = beat.Answer.GetProperty("edits");
            if (edits.GetArrayLength() == 0)
            {
                continue;
            }

            withEdits++;
            JsonElement now = beat.Answer.GetProperty("battle");
            GoldenCase? earlier = beats.FirstOrDefault(other => other.Args[0].GetRawText() == beat.Args[0].GetRawText()
                && other.Args[2].GetString() == beat.Args[2].GetString()
                && other.Answer.GetProperty("after").GetProperty("battle").GetProperty("tacticalTurnNumber").GetInt32() == now.GetProperty("tacticalTurnNumber").GetInt32());
            // The first edit of a battle usually follows beats that were played but not recorded, so its start is unknown. Then the snapshot after that edit is the start of the next one.
            int first = earlier is null ? 1 : 0;
            leftOut += first;
            if (first >= edits.GetArrayLength())
            {
                continue;
            }

            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = earlier is null ? beat.Answer.GetProperty("before") : earlier.Answer.GetProperty("after").GetProperty("state");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            JsonElement snapshot = earlier is null ? edits[0].GetProperty("battle") : earlier.Answer.GetProperty("after").GetProperty("battle");
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot, opening, names), state, snapshot, map);
            state = state with { Battle = battle };
            foreach (JsonElement edit in edits.EnumerateArray().Skip(first))
            {
                JsonElement row = edit.GetProperty("edit");
                SubUnitId? unit = row.GetProperty("landUnitId").ValueKind == JsonValueKind.Null ? null : SubUnitId.TryParse(row.GetProperty("landUnitId").GetString());
                SlotEdit port = new(HexCell.Parse(row.GetProperty("h3Index").GetString() ?? string.Empty), SubUnitId.TryParse(row.GetProperty("navalUnitId").GetString()) ?? throw new InvalidDataException("Bad carrier"), row.GetProperty("slotIndex").GetInt32(), unit);
                SlotEditResult result = SlotEdits.Apply(BattleContext.Of(map, state, battle), battle.Parties.Lead, port);
                compared++;
                string? wanted = edit.GetProperty("refused").GetString();
                if (wanted != result.Refusal)
                {
                    differences.Add($"{beat.Args[2].GetString()} slot {port.Slot} of {port.Carrier}: wanted refusal '{wanted}', got '{result.Refusal}'");
                }

                if (wanted is not null)
                {
                    refused++;
                    continue;
                }

                if (result.State is not { } edited || result.Battle is not { } editedBattle)
                {
                    differences.Add($"{beat.Args[2].GetString()} slot {port.Slot} of {port.Carrier}: no state after an accepted edit");
                    continue;
                }

                Battle wantedBattle = ExportedBattleSnapshots.Read(edit.GetProperty("battle"), opening, names);
                string[] want = [.. wantedBattle.SubUnits.Select(sub => $"{sub.Id}|{sub.Cell}|{sub.EmbarkedOn}").Order(StringComparer.Ordinal)];
                string[] have = [.. editedBattle.SubUnits.Select(sub => $"{sub.Id}|{sub.Cell}|{sub.EmbarkedOn}").Order(StringComparer.Ordinal)];
                if (!want.SequenceEqual(have))
                {
                    differences.Add($"{beat.Args[2].GetString()} slot {port.Slot} of {port.Carrier}: wanted only {string.Join(",", want.Except(have).Take(3))}, got only {string.Join(",", have.Except(want).Take(3))}");
                }

                state = edited with { Battle = editedBattle };
                battle = editedBattle;
            }
        }

        Assert.Equal(BeatsWithEdits, withEdits);
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} edits differ. First: {string.Join(" | ", differences.Take(5))}");
        Console.WriteLine($"Slot edits: {compared} compared, {refused} refused, {leftOut} first edits left out for want of an earlier recorded beat.");
        Assert.Equal(ExpectedLeftOut, leftOut);
        Assert.Equal(ExpectedCompared, compared);
    }
}
