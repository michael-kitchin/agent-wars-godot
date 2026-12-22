using AgentWars.Core.Logging;

namespace AgentWars.Core.Tests.Logging;

/// <summary>Tests of the mark that says a fault was logged.</summary>
/// <remarks>
/// <para>Purpose: Proves that a fault is marked once, that the mark survives wrapping, that a long chain is safe, and that the outline holds no message.</para>
/// <para>When to use: Run them after a change to the logger's fault handling.</para>
/// <para>Expected outcome: Each test passes and the logger is reset after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class LoggedFaultsTests : IDisposable
{
    /// <summary>The lines that the logger wrote in this test.</summary>
    private readonly List<string> _lines = [];

    /// <summary>Restores the default settings so later tests start clean.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>An exception that nothing marked is not marked.</summary>
    [Fact]
    public void AnUnmarkedExceptionIsNotMarked() => Assert.False(LoggedFaults.IsMarked(new InvalidOperationException("x")));

    /// <summary>After <see cref="LoggedFaults.Mark"/> the exception is marked.</summary>
    [Fact]
    public void AMarkedExceptionIsMarked()
    {
        var exception = new InvalidOperationException("x");

        LoggedFaults.Mark(exception);

        Assert.True(LoggedFaults.IsMarked(exception));
    }

    /// <summary>A marked inner exception counts for the exception around it.</summary>
    [Fact]
    public void AMarkedInnerExceptionCounts()
    {
        var inner = new InvalidOperationException("inner");
        LoggedFaults.Mark(inner);

        Assert.True(LoggedFaults.IsMarked(new InvalidOperationException("outer", inner)));
        Assert.True(LoggedFaults.IsMarked(new AggregateException(new TimeoutException(), inner)));
    }

    /// <summary>A chain of forty exceptions that were not marked is followed to a limit and returns false.</summary>
    [Fact]
    public void ALongUnmarkedChainReturnsFalse()
    {
        Exception chain = new InvalidOperationException("0");
        for (int index = 1; index < 40; index++)
        {
            chain = new InvalidOperationException(index.ToString(System.Globalization.CultureInfo.InvariantCulture), chain);
        }

        Assert.False(LoggedFaults.IsMarked(chain));
    }

    /// <summary>The error line is logged, with the exception's text, and the exception is marked.</summary>
    [Fact]
    public void ErrorLogsTheLineAndMarksTheException()
    {
        GameLog.Configure(LogLevel.Info, new Lines(_lines));
        var exception = new InvalidOperationException("a test fault");

        LoggedFaults.Error(exception, "It failed on turn {0}", 3);

        string line = Assert.Single(_lines);
        Assert.StartsWith("It failed on turn 3: ", line, StringComparison.Ordinal);
        Assert.Contains("a test fault", line, StringComparison.Ordinal);
        Assert.True(LoggedFaults.IsMarked(exception));
    }

    /// <summary>The outline of a wrapped exception holds both type names and a frame, and no message.</summary>
    [Fact]
    public void TheOutlineHoldsTheTypesAndTheStackButNotTheMessage()
    {
        Exception wrapped;
        try
        {
            try
            {
                throw new IOException("Cannot open D:/Saves/example.sqlite");
            }
            catch (IOException inner)
            {
                throw new InvalidOperationException("Wrapper for D:/Saves/example.sqlite", inner);
            }
        }
        catch (InvalidOperationException caught)
        {
            wrapped = caught;
        }

        string outline = LoggedFaults.Outline(wrapped);

        Assert.Contains(nameof(InvalidOperationException), outline, StringComparison.Ordinal);
        Assert.Contains(nameof(IOException), outline, StringComparison.Ordinal);
        Assert.Contains("   at ", outline, StringComparison.Ordinal);
        Assert.DoesNotContain("example.sqlite", outline, StringComparison.Ordinal);
        Assert.DoesNotContain('\r', outline);
    }

    /// <summary>Collects the lines of one test.</summary>
    /// <param name="lines">Where the lines go.</param>
    private sealed class Lines(List<string> lines) : ILogSink
    {
        /// <summary>Keeps the line.</summary>
        /// <param name="level">The severity, ignored.</param>
        /// <param name="line">The text.</param>
        public void Write(LogLevel level, string line) => lines.Add(line);
    }
}
