using AgentWars.Core.Logging;

namespace AgentWars.Core.Tests.Logging;

/// <summary>Tests of the first line of a log.</summary>
/// <remarks>
/// <para>Purpose: Proves the exact form of the header, the wording for a build with no version, and that it is one line.</para>
/// <para>When to use: Run them after a change to <see cref="LogHeaders"/>.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LogHeadersTests
{
    /// <summary>The start time, with an offset that is not the machine's.</summary>
    private static readonly DateTimeOffset Started = new(2026, 12, 21, 14, 3, 7, TimeSpan.FromHours(1));

    /// <summary>A version, a time with an offset and three facts give the exact line.</summary>
    [Fact]
    public void TheLineHasTheVersionTheTimeAndTheFacts() =>
        Assert.Equal("Agent Wars 0.1.0-preview.1 started 2026-12-21 14:03:07 +01:00 on Windows 11, .NET 10.0.1, local host", LogHeaders.Line("0.1.0-preview.1", Started, ["Windows 11", ".NET 10.0.1", "local host"]));

    /// <summary>A build with no version says that it is a development build.</summary>
    [Fact]
    public void ABuildWithNoVersionIsADevelopmentBuild() =>
        Assert.StartsWith("Agent Wars development build started ", LogHeaders.Line(null, Started, ["Linux"]), StringComparison.Ordinal);

    /// <summary>The line holds no line break.</summary>
    [Fact]
    public void TheLineIsOneLine() =>
        Assert.DoesNotContain('\n', LogHeaders.Line("1.0.0", Started, ["a", "b"]));
}
