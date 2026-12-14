using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Tests.ModelCalls;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Checks what a model is told, and what is logged, when a tool throws.</summary>
/// <remarks>
/// <para>Purpose: A fault in one tool must cost the seat only that call, and the exception text must stay out of the model's reach. The shared logger is process-wide, so the class runs in the logger collection.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The fixed internal-error answer, the exception in the log, and a working workspace afterwards.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ToolRunnerTests : IDisposable
{
    /// <summary>The text of the exception that the failing tool throws.</summary>
    /// <remarks>
    /// <para>Purpose: A marker that a test can look for in the answer and in the log.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A text that no real tool answer holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Marker = "marker-of-the-thrown-fault";

    /// <summary>Everything that the logger wrote during the test.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test search the log at its finest level.</para>
    /// <para>When to use: After the calls.</para>
    /// <para>Expected outcome: Every line since the constructor ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly KeyStaysHiddenTests.CapturingSink _sink = new();

    /// <summary>Captures all log levels.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a test with a logger that records everything.</para>
    /// <para>When to use: xUnit makes one for each test.</para>
    /// <para>Expected outcome: The logger writes to the sink at debug level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ToolRunnerTests() => GameLog.Configure(LogLevel.Debug, _sink);

    /// <summary>Resets the logger.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the sink from leaking into other tests.</para>
    /// <para>When to use: xUnit calls it after each test.</para>
    /// <para>Expected outcome: The logger writes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A tool that throws gives the fixed answer and the exception goes to the log.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing else tests what a model reads when a tool fails.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Exactly the error JSON that the tools answer with, no exception text in it, and a log line that holds the exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AToolThatThrowsGivesTheFixedAnswerAndIsLogged()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");

        string answer = ToolRunner.Execute(workspace, "rules", "{}", (_, _) => throw new InvalidOperationException(Marker));

        Assert.Equal("{\"status\":\"error\",\"error\":\"The tool failed due to an internal error.\"}", answer);
        Assert.DoesNotContain(Marker, answer, StringComparison.Ordinal);
        Assert.Contains(_sink.Lines, line => line.Contains("The tool rules failed", StringComparison.Ordinal)
            && line.Contains(nameof(InvalidOperationException), StringComparison.Ordinal)
            && line.Contains(Marker, StringComparison.Ordinal));
    }

    /// <summary>The workspace still works after a tool failed.</summary>
    /// <remarks>
    /// <para>Purpose: A fault in one call must not spoil the next one of the same consultation.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A call to the rules tool on the same workspace answers with its usual text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNextCallOnTheSameWorkspaceStillWorks()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");
        HashSet<string> enabled = new(StringComparer.Ordinal) { "rules" };

        string expected = ToolRunner.Run(workspace, enabled, "rules", "{}");
        _ = ToolRunner.Execute(workspace, "rules", "{}", (_, _) => throw new InvalidOperationException(Marker));
        string after = ToolRunner.Run(workspace, enabled, "rules", "{}");

        Assert.Equal(expected, after);
        Assert.DoesNotContain("internal error", after, StringComparison.Ordinal);
    }

    /// <summary>A tool that answers is passed through unchanged.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the guard writes the answer the way the dispatch always did.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The answer object as JSON text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AToolThatAnswersIsWrittenAsJson()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");

        string answer = ToolRunner.Execute(workspace, "rules", "{}", (_, _) => new JsonObject { ["ok"] = true });

        Assert.Equal("{\"ok\":true}", answer);
    }
}
