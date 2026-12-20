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
                if (RefusalDifference($"{beat.Args[2].GetString()} slot {port.Slot} of {port.Carrier}", wanted, result.Refusal) is { } refusalDifference)
                {
                    differences.Add(refusalDifference);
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
                if (SubUnitDifference($"{beat.Args[2].GetString()} slot {port.Slot} of {port.Carrier}", want, have) is { } subUnitDifference)
                {
                    differences.Add(subUnitDifference);
                }

                state = edited with { Battle = editedBattle };
                battle = editedBattle;
            }
        }

        Assert.Equal(BeatsWithEdits, withEdits);
        NamedDifferences.Check(differences, ShipUnloadsInABattle);
        Console.WriteLine($"Slot edits: {compared} compared, {refused} refused, {leftOut} first edits left out for want of an earlier recorded beat.");
        Assert.Equal(ExpectedLeftOut, leftOut);
        Assert.Equal(ExpectedCompared, compared);
    }

    /// <summary>Compares the refusal of an edit with the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the comparison of refusals, so that a test can prove that it fails.</para>
    /// <para>When to use: By the replay of every edit and by <see cref="AChangedEditResultIsReported"/>.</para>
    /// <para>Expected outcome: Null when both refused for the same reason or both accepted, else a line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The beat, slot and carrier.</param>
    /// <param name="wanted">The reference's refusal, or null.</param>
    /// <param name="got">The port's refusal, or null.</param>
    /// <summary>The seven edits that the port accepts or refuses another way because a ship may now unload in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refused every ship unload in a battle with "Debark is not available at this location.", because it asked the strategic table about the battle's own cell. The port asks about the battle's hex. Four of the edits unload at a port and are accepted. Three name slot 0, and slots start at 1, so the port gets as far as the next check and refuses them with the carrier's slot count. After each, the test goes on from the reference's state.</para>
    /// <para>When to use: By <see cref="EverySlotEditEndsAsTheReferenceDid"/>.</para>
    /// <para>Expected outcome: Seven rows, each found exactly once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly NamedDifference[] ShipUnloadsInABattle =
    [
        Unloaded("tb-813cbffffffffff-1700000000086", 2, "h1-n2-s2", null),
        Unloaded("tb-81043ffffffffff-1700000000158", 1, "h1-n2-s2", null),
        Unloaded("tb-81b2fffffffffff-1700000000182", 2, "h1-n2-s2", null),
        Unloaded("tb-822b07fffffffff-1700000000226", 1, "h1-n2-s3", null),
        Unloaded("tb-83184dfffffffff-1700000000090", 0, "h1-n2-s3", "That carrier has only 4 cargo slots."),
        Unloaded("tb-822aaffffffffff-1700000000094", 0, "h1-n2-s2", "That carrier has only 4 cargo slots."),
        Unloaded("tb-81483ffffffffff-1700000000194", 0, "h1-n2-s2", "That carrier has only 4 cargo slots."),
    ];

    /// <summary>Names one listed difference.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the text that <see cref="RefusalDifference"/> gives for a ship's unload.</para>
    /// <para>When to use: By <see cref="ShipUnloadsInABattle"/>.</para>
    /// <para>Expected outcome: The difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle's id.</param>
    /// <param name="slot">The slot of the edit.</param>
    /// <param name="ship">The ship's sub-unit id.</param>
    /// <param name="got">The port's refusal, or null when it accepts.</param>
    private static NamedDifference Unloaded(string battle, int slot, string ship, string? got) =>
        new("A ship may unload in a battle where its hex allows it", $"{battle} slot {slot} of {ship}: wanted refusal 'Debark is not available at this location.', got '{got}'");

    private static string? RefusalDifference(string label, string? wanted, string? got) =>
        wanted == got ? null : $"{label}: wanted refusal '{wanted}', got '{got}'";

    /// <summary>Compares the sub-units after an accepted edit with the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the comparison of the cargo after an edit, so that a test can prove that it fails.</para>
    /// <para>When to use: By the replay of every accepted edit and by <see cref="AChangedEditResultIsReported"/>.</para>
    /// <para>Expected outcome: Null when the rows are equal, else a line with the rows that only one side has.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The beat, slot and carrier.</param>
    /// <param name="want">The reference's rows.</param>
    /// <param name="have">The port's rows.</param>
    private static string? SubUnitDifference(string label, string[] want, string[] have) =>
        want.SequenceEqual(have) ? null : $"{label}: wanted only {string.Join(",", want.Except(have).Take(3))}, got only {string.Join(",", have.Except(want).Take(3))}";

    /// <summary>A refusal that differs, or a sub-unit that only one side has, is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparisons can fail: a refusal where the reference accepted, an acceptance where it refused, another reason, and a changed or missing row each give a line.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A line for each change and none for equal values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangedEditResultIsReported()
    {
        Assert.Null(RefusalDifference("b", null, null));
        Assert.Null(RefusalDifference("b", "Full.", "Full."));
        Assert.NotNull(RefusalDifference("b", null, "Full."));
        Assert.NotNull(RefusalDifference("b", "Full.", null));
        Assert.NotNull(RefusalDifference("b", "Full.", "Wrong cell."));
        Assert.Null(SubUnitDifference("b", ["a|1|x"], ["a|1|x"]));
        Assert.Contains("got only a|2|x", SubUnitDifference("b", ["a|1|x"], ["a|2|x"]), StringComparison.Ordinal);
        Assert.Contains("wanted only c|3|y", SubUnitDifference("b", ["a|1|x", "c|3|y"], ["a|1|x"]), StringComparison.Ordinal);
    }
}
