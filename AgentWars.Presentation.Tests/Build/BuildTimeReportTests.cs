using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Presentation.Build;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Tests for the report of the build timing trial.</summary>
/// <remarks>
/// <para>Purpose: The medians are the numbers that get compared, and the file must read the same on every machine.</para>
/// <para>When to use: After a change to the report.</para>
/// <para>Expected outcome: Right medians and stable JSON.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildTimeReportTests
{
    /// <summary>An odd count takes the middle value, an even count the mean of the two middle ones, and no run gives 0.</summary>
    [Theory]
    [InlineData(new double[] { 5, 1, 3 }, 3)]
    [InlineData(new double[] { 7, 1, 2, 3 }, 2.5)]
    [InlineData(new double[0], 0)]
    public void TheMedianIsTheMiddle(double[] times, double expected)
    {
        BuildTimeReport report = new([.. times.Select(Run)], null);

        Assert.Equal(expected, report.MedianPressToLastViewMs);
        Assert.Equal(expected, report.MedianFirstEditToLastViewMs);
    }

    /// <summary>The file has its field names, no carriage return and a dot for the decimal mark.</summary>
    [Fact]
    public void TheJsonHasItsNames()
    {
        string json = new BuildTimeReport([Run(12.5)], "No build hex is listed.").ToJson();

        using var document = JsonDocument.Parse(json);
        foreach (string name in new[] { "runs", "medianPressToLastViewMs", "medianFirstEditToLastViewMs", "refusal" })
        {
            Assert.True(document.RootElement.TryGetProperty(name, out _), name);
        }

        Assert.DoesNotContain("\r", json, StringComparison.Ordinal);
        Assert.Contains("12.5", json, StringComparison.Ordinal);
    }

    private static BuildTimeRun Run(double milliseconds) => new() { PressToLastViewMs = milliseconds, FirstEditToLastViewMs = milliseconds, Edits = 40, Requests = 40, ViewsShown = 1, ViewsSkipped = 0 };
}
