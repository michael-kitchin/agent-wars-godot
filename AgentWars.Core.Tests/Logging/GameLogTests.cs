using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Tests.Logging;

/// <summary>The shared logger is process-wide state, so every test that sets it runs one at a time.</summary>
/// <remarks>
/// <para>Purpose: Names the xUnit collection that turns off parallelism for logger tests.</para>
/// <para>When to use: Mark any test class that calls <see cref="GameLog.Configure"/>.</para>
/// <para>Expected outcome: Tests in the collection never overlap.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[CollectionDefinition("SharedLogger", DisableParallelization = true)]
public sealed class SharedLoggerGroup;

/// <summary>Tests the logger's level check, culture handling and error text.</summary>
/// <remarks>
/// <para>Purpose: Proves the logger's contract: lazy formatting, invariant numbers, literal braces and exceptions.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes and the logger is reset after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class GameLogTests : IDisposable
{
    /// <summary>Collects what the logger writes so a test can inspect it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test its own recording sink.</para>
    /// <para>When to use: Used by each test.</para>
    /// <para>Expected outcome: An empty sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly RecordingSink _sink = new();

    /// <summary>Restores the default settings so later tests start clean.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the shared logger from leaking a sink between tests.</para>
    /// <para>When to use: xUnit calls it after each test.</para>
    /// <para>Expected outcome: The logger writes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A line below the minimum is not written, and its arguments are never formatted.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the level check comes before formatting.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: No lines and no exception from the argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BelowMinimumIsNotWrittenOrFormatted()
    {
        GameLog.Configure(LogLevel.Error, _sink);

        GameLog.Debug("value {0}", new ThrowingArgument());

        Assert.Empty(_sink.Lines);
    }

    /// <summary>Numbers format the same under a culture that writes decimal commas.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the logger uses the invariant culture.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: The line reads roll 1.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NumbersFormatWithInvariantCulture()
    {
        GameLog.Configure(LogLevel.Info, _sink);
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            GameLog.Info("roll {0}", 1.5);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }

        Assert.Equal("roll 1.5", Assert.Single(_sink.Lines));
    }

    /// <summary>Braces in a message with no arguments are kept as written.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a plain message is never run through the formatter.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: The braces survive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BracesWithoutArgumentsAreKept()
    {
        GameLog.Configure(LogLevel.Info, _sink);

        // The analyzer rightly sees a bad format string. The test proves the logger treats it as plain text.
#pragma warning disable CA2241
        GameLog.Info("literal {braces} stay");
#pragma warning restore CA2241

        Assert.Equal("literal {braces} stay", Assert.Single(_sink.Lines));
    }

    /// <summary>An error line carries the exception's text.</summary>
    /// <remarks>
    /// <para>Purpose: Proves errors include the exception object.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: The message, then the exception text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ErrorIncludesTheException()
    {
        GameLog.Configure(LogLevel.Info, _sink);

        GameLog.Error(new InvalidOperationException("boom"), "failed for {0}", "seat1");

        string line = Assert.Single(_sink.Lines);
        Assert.StartsWith("failed for seat1: ", line, StringComparison.Ordinal);
        Assert.Contains("boom", line, StringComparison.Ordinal);
    }

    /// <summary>A sink that keeps every line in memory.</summary>
    private sealed class RecordingSink : ILogSink
    {
        /// <summary>The lines written so far.</summary>
        /// <remarks>
        /// <para>Purpose: Lets a test read what the logger wrote.</para>
        /// <para>When to use: Read by each test.</para>
        /// <para>Expected outcome: The recorded lines in order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<string> Lines { get; } = [];

        /// <summary>Records one line.</summary>
        /// <remarks>
        /// <para>Purpose: Lets a test read what the logger wrote.</para>
        /// <para>When to use: Only the logger calls it.</para>
        /// <para>Expected outcome: The line is appended.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="level">The severity, ignored.</param>
        /// <param name="line">The text to keep.</param>
        public void Write(LogLevel level, string line) => Lines.Add(line);
    }

    /// <summary>An argument that fails the test if anything formats it.</summary>
    private sealed class ThrowingArgument
    {
        /// <summary>Always throws, to prove the logger did not format the argument.</summary>
        /// <remarks>
        /// <para>Purpose: Fails the test if the logger formats an argument below the minimum level.</para>
        /// <para>When to use: Only the logger could call it.</para>
        /// <para>Expected outcome: It never returns.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">Always thrown.</exception>
        public override string ToString() => throw new InvalidOperationException("The argument was formatted.");
    }
}
