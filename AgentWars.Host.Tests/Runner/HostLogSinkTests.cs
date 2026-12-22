using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the sink of the host program's log.</summary>
/// <remarks>
/// <para>Purpose: Proves that each line gets a time and loses the home folder on the console and in the file, and that a file that stops working leaves the console going.</para>
/// <para>When to use: Run them after a change to <see cref="HostLogSink"/>.</para>
/// <para>Expected outcome: The console is a stand-in that keeps its lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostLogSinkTests
{
    /// <summary>A made-up home folder.</summary>
    private const string Home = "C:\\Users\\Alex Doe";

    /// <summary>A line with the home folder is written with a tilde to both outputs, after a time.</summary>
    [Fact]
    public void ALineLosesTheHomeFolderAndGainsATimeOnBothOutputs()
    {
        using var folder = new TemporaryFolder();
        var console = new Lines();
        using HostLogFile file = HostLogFile.Open(folder.Path, DateTimeOffset.Now, 1)!;
        var sink = new HostLogSink(console, file, Home, ignoreCase: true);

        sink.Write(LogLevel.Info, "Saved to C:\\Users\\Alex Doe\\AgentWars\\matches\\a.sqlite");

        string expected = "~\\AgentWars\\matches\\a.sqlite";
        string shown = Assert.Single(console.Written);
        Assert.Matches(@"^\d\d:\d\d:\d\d\.\d{3} Saved to ", shown);
        Assert.EndsWith(expected, shown, StringComparison.Ordinal);
        Assert.DoesNotContain("Alex", shown, StringComparison.Ordinal);
        using var reader = new StreamReader(new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        Assert.Equal(shown + "\n", reader.ReadToEnd());
    }

    /// <summary>A file that fails is left out with one line on the console, and the console goes on.</summary>
    [Fact]
    public void AFileThatFailsLeavesTheConsoleGoing()
    {
        using var folder = new TemporaryFolder();
        var console = new Lines();
        HostLogFile file = HostLogFile.Open(folder.Path, DateTimeOffset.Now, 1)!;
        file.Dispose();
        var sink = new HostLogSink(console, file, null, ignoreCase: false);

        sink.Write(LogLevel.Info, "one");
        sink.Write(LogLevel.Info, "two");

        Assert.Equal(3, console.Written.Count);
        Assert.EndsWith("one", console.Written[0], StringComparison.Ordinal);
        Assert.EndsWith("The log file could not be written, so the log goes to the console only", console.Written[1], StringComparison.Ordinal);
        Assert.EndsWith("two", console.Written[2], StringComparison.Ordinal);
    }

    /// <summary>A console stand-in that keeps its lines.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what the sink wrote to the console without redirecting it.</para>
    /// <para>When to use: Pass it as the sink's console part.</para>
    /// <para>Expected outcome: Every line in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Lines : ILogSink
    {
        /// <summary>The lines written.</summary>
        public List<string> Written { get; } = [];

        /// <summary>Keeps one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => Written.Add(line);
    }
}
