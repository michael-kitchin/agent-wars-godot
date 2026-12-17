using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Tests.Diagnostics;

/// <summary>Checks the first line of a run's log.</summary>
/// <remarks>
/// <para>Purpose: The header names what a bug report needs and nothing personal.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The exact line for made-up facts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LogHeaderTests
{
    /// <summary>A fixed start time with a positive offset.</summary>
    private static readonly DateTimeOffset Started = new(2026, 12, 16, 14, 3, 7, TimeSpan.FromHours(1));

    /// <summary>Made-up facts for the cases.</summary>
    private static readonly LogHeaderFacts Full = new("0.1.0-preview.1", "Windows 10.0.19045", "4.7.2-stable (official)", "forward_plus (vulkan)", "Example Card", Started);

    /// <summary>The full line has every fact.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the format.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLineHasEveryFact()
    {
        Assert.Equal("Agent Wars 0.1.0-preview.1 started 2026-12-16 14:03:07 +01:00 on Windows 10.0.19045, Godot 4.7.2-stable (official), renderer forward_plus (vulkan), GPU Example Card", LogHeader.Line(Full));
    }

    /// <summary>A build with no version and no adapter says so.</summary>
    /// <remarks>
    /// <para>Purpose: A development build and a headless run are named, not left blank.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: "development build" and "no display".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingFactsReadAsWords()
    {
        string line = LogHeader.Line(Full with { Version = null, Adapter = " " });
        Assert.StartsWith("Agent Wars development build started ", line, StringComparison.Ordinal);
        Assert.EndsWith("GPU no display", line, StringComparison.Ordinal);
    }

    /// <summary>The header is one line.</summary>
    /// <remarks>
    /// <para>Purpose: Each log entry starts on its own line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No line break.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHeaderIsOneLine()
    {
        Assert.DoesNotContain('\n', LogHeader.Line(Full));
    }
}
