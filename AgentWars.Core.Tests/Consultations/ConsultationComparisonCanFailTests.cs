using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Consultations;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Proves that the comparisons of the consultation replays report a difference.</summary>
/// <remarks>
/// <para>Purpose: A comparison that cannot fail would let the gate pass on nothing. Each test changes one value of the data that a comparison reads and asserts that the comparison names it.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every changed value is reported, and an unchanged value is not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultationComparisonCanFailTests
{
    /// <summary>Builds a result that has the given tool counts and no orders.</summary>
    /// <remarks>
    /// <para>Purpose: The tool count comparison reads only the counts of the result.</para>
    /// <para>When to use: By the tests of the tool count comparison.</para>
    /// <para>Expected outcome: A finished result with those counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counts">The counts by group.</param>
    private static ConsultResult ResultWith(params (string Group, int Count)[] counts) => new()
    {
        Kind = ConsultOutcomeKind.Finished,
        ToolCounts = counts.ToImmutableDictionary(pair => pair.Group, pair => pair.Count, StringComparer.Ordinal),
        Usage = new ConsultUsage(),
        Telemetry = new ConsultTelemetry(),
    };

    /// <summary>Reads an exported answer that holds only the given counts.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the comparison the exported side of a case.</para>
    /// <para>When to use: By the tests of the tool count comparison.</para>
    /// <para>Expected outcome: A JSON element with the toolInvocationCounts member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counts">The JSON text of the counts object.</param>
    private static JsonElement AnswerWith(string counts) => JsonDocument.Parse($"{{\"toolInvocationCounts\":{counts}}}").RootElement;

    /// <summary>The tool count comparison reports a missing group, a changed count and an extra count.</summary>
    /// <remarks>
    /// <para>Purpose: The events and precomputation counts were once left out because the port had no group for them, and the comparison must not do that again.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No line when the counts are equal, and exactly one line for each kind of difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AToolCountThatDiffersIsReported()
    {
        List<string> found = [];
        ConsultationReplayTests.CompareToolCounts(found, "same", ResultWith(("events", 2), ("planning", 1)), AnswerWith("{\"events\":2,\"planning\":1}"));
        Assert.Empty(found);

        ConsultationReplayTests.CompareToolCounts(found, "missing", ResultWith(("planning", 1)), AnswerWith("{\"events\":2,\"planning\":1}"));
        Assert.Single(found);
        Assert.Contains("no such group", found[0], StringComparison.Ordinal);

        found.Clear();
        ConsultationReplayTests.CompareToolCounts(found, "changed", ResultWith(("events", 3), ("planning", 1)), AnswerWith("{\"events\":2,\"planning\":1}"));
        Assert.Single(found);
        Assert.Contains("used 3 times, wanted 2", found[0], StringComparison.Ordinal);

        found.Clear();
        ConsultationReplayTests.CompareToolCounts(found, "extra", ResultWith(("events", 2), ("planning", 1), ("memory", 1)), AnswerWith("{\"events\":2,\"planning\":1}"));
        Assert.Single(found);
        Assert.Contains("the reference none", found[0], StringComparison.Ordinal);
    }

    /// <summary>The comparison of two lists of rows reports a changed row.</summary>
    /// <remarks>
    /// <para>Purpose: The overrides and subscriptions of every consultation pass through this comparison.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No line for equal lists, and one line that names the first differing place for a changed row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowThatDiffersIsReported()
    {
        List<string> found = [];
        ConsultEventsTests.Compare(found, "same", "overrides", ["a", "b"], ["a", "b"]);
        Assert.Empty(found);

        ConsultEventsTests.Compare(found, "changed", "overrides", ["a", "c"], ["a", "b"]);
        Assert.Single(found);
        Assert.Contains("differ at 1 of 2/2", found[0], StringComparison.Ordinal);
    }
}
