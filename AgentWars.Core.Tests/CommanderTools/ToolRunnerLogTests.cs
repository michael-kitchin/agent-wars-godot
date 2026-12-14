using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Tests.Logging;
using AgentWars.Core.Tests.ModelCalls;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Checks which tool names the runner writes to the debug log.</summary>
/// <remarks>
/// <para>Purpose: A tool name that is not enabled is the model's own text, so it must never reach the log. The shared logger is process-wide, so the class runs in the logger collection.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Only the names of enabled tools are logged, and the logger is reset after each test.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ToolRunnerLogTests : IDisposable
{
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
    public ToolRunnerLogTests() => GameLog.Configure(LogLevel.Debug, _sink);

    /// <summary>Resets the logger.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the sink from leaking into other tests.</para>
    /// <para>When to use: xUnit calls it after each test.</para>
    /// <para>Expected outcome: The logger writes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A name that is not enabled is refused and never logged.</summary>
    /// <remarks>
    /// <para>Purpose: A model could write anything as a tool name, including a memory key or a unit ID, and the log must not hold it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The refusal names the tool, and no log line holds the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANameThatIsNotEnabledIsRefusedAndNotLogged()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");

        string answer = ToolRunner.Run(workspace, new HashSet<string>(StringComparer.Ordinal) { "rules" }, "made-up-secret-name", "{}");

        Assert.Contains("Tool made-up-secret-name is disabled.", answer, StringComparison.Ordinal);
        Assert.DoesNotContain(_sink.Lines, line => line.Contains("made-up-secret-name", StringComparison.Ordinal));
    }

    /// <summary>The name of an enabled tool is logged when it runs.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the debug line that follows a call, so the fix for the disabled names does not remove the log of the real ones.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One line names the rules tool.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNameOfAnEnabledToolIsLogged()
    {
        ConsultWorkspace workspace = ExportedWorkspace.First("europe");

        _ = ToolRunner.Run(workspace, new HashSet<string>(StringComparer.Ordinal) { "rules" }, "rules", "{}");

        Assert.Contains(_sink.Lines, line => line.Contains("Running the tool rules", StringComparison.Ordinal));
    }
}
