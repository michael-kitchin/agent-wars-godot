using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the exported sealift files read and hold the totals the port's transport tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated export before a transport test misreports.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals that were checked when the export was written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedSealiftFileTests
{
    /// <summary>The totals over the 30 exported turns.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts of cargo rows and orders.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every total equals the one that was checked when the export was written.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheTurnsHoldTheirTotals()
    {
        IReadOnlyList<JsonElement> results = [.. ExportedSealift.Turns().Select(entry => entry.Answer)];
        int Cargo(string field) => results.Sum(result => result.GetProperty(field).GetArrayLength());
        int BeforeCargo() => results.Sum(result => result.GetProperty("before").GetProperty("cargo").GetArrayLength());
        int AfterCargo() => results.Sum(result => result.GetProperty("after").GetProperty("cargo").GetArrayLength());
        int Orders(bool human, string list) => results.Sum(result => result.GetProperty("orders").EnumerateArray()
            .Where(side => (side[0].GetString() == "human") == human).Sum(side => side[1].GetProperty(list).GetArrayLength()));
        int Kept(bool human) => results.Sum(result => result.GetProperty("keptMoves").EnumerateArray()
            .Where(side => (side[0].GetString() == "human") == human).Sum(side => side[1].GetArrayLength()));

        Assert.Equal(30, results.Count);
        Assert.Equal([951, 721, 789], [BeforeCargo(), Cargo("cargoAfterReplies"), AfterCargo()]);
        Assert.Equal(521, Orders(false, "boardings") + Orders(true, "boardings"));
        Assert.Equal([109, 504], [Orders(true, "moves"), Orders(false, "moves")]);
        Assert.Equal(273, Kept(false));
    }

    /// <summary>The totals of the slot, hex and Neutral files.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the case counts and the sizes of the three smaller files.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 9 slot cases with 60 edits each of which 277 were accepted, 3 hex cases with 842, 272 and 305 rows, and 15 Neutral cases.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheOtherFilesHoldTheirTotals()
    {
        IReadOnlyList<GoldenCase> slots = ExportedSealift.Slots();
        IEnumerable<JsonElement> edits = slots.SelectMany(entry => entry.Answer.GetProperty("edits").EnumerateArray());
        IReadOnlyList<GoldenCase> neutral = ExportedSealift.Neutral();
        int Standing(string type) => neutral.Sum(entry => entry.Answer.GetProperty("after").GetProperty("standing").EnumerateArray().Count(row => row[1].GetString() == type));
        int fewer = neutral.Sum(entry => entry.Answer.GetProperty("before").GetProperty("units").GetArrayLength() - entry.Answer.GetProperty("after").GetProperty("units").GetArrayLength());

        Assert.Equal(9, slots.Count);
        Assert.All(slots, entry => Assert.Equal(60, entry.Answer.GetProperty("edits").GetArrayLength()));
        Assert.Equal(277, edits.Count(edit => edit.GetProperty("refused").ValueKind == JsonValueKind.Null));
        Assert.Equal([842, 272, 305], ExportedSealift.Hexes().Select(entry => entry.Answer.GetProperty("hexes").GetArrayLength()));
        Assert.Equal(15, neutral.Count);
        Assert.Equal([70, 28], [Standing("defend"), Standing("march")]);
        Assert.Equal(24, fewer);
    }
}
