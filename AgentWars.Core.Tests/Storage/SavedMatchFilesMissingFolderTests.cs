using AgentWars.Core.Logging;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that a matches folder that does not exist yet is no fault.</summary>
/// <remarks>
/// <para>Purpose: Proves that the first start of the game on a new machine, before any match was saved, logs no error line.</para>
/// <para>When to use: Run after a change to <see cref="SavedMatchFiles"/>.</para>
/// <para>Expected outcome: The list is empty and nothing is logged at the error level.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class SavedMatchFilesMissingFolderTests : IDisposable
{
    /// <summary>Collects every line that the logger writes in one test.</summary>
    private readonly LineSink _sink = new();

    /// <summary>Restores the default logger settings so later tests start clean.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A folder that was never made gives an empty list and writes no error.</summary>
    [Fact]
    public void AMissingFolderIsEmptyAndLogsNoError()
    {
        GameLog.Configure(LogLevel.Debug, _sink);
        using var folder = new TemporaryFolder();
        string missing = Path.Combine(folder.Path, "never-made");

        Assert.Empty(SavedMatchFiles.Newest(missing, 8));
        Assert.Null(SavedMatchFiles.NewestUnfinished(missing, 40));
        Assert.DoesNotContain(_sink.Levels, level => level >= LogLevel.Error);
    }

    /// <summary>A sink that remembers the level of each line.</summary>
    private sealed class LineSink : ILogSink
    {
        /// <summary>Gets the levels of the lines written so far.</summary>
        public List<LogLevel> Levels { get; } = [];

        /// <summary>Remembers the level of one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="message">The line, which is not kept.</param>
        public void Write(LogLevel level, string message) => Levels.Add(level);
    }
}
