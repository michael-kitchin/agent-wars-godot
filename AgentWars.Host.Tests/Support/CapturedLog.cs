using System.Collections.Concurrent;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Tests.Support;

/// <summary>Keeps what the shared logger writes during a test.</summary>
/// <remarks>
/// <para>Purpose: Lets a test read the log lines of the code under test, and puts the logger back when the test ends.</para>
/// <para>When to use: In a test class that is in the SharedLogger collection, because the logger is process-wide. Make one at the start of the test and dispose it at the end.</para>
/// <para>Expected outcome: Every line from the given level up is kept in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CapturedLog : ILogSink, IDisposable
{
    /// <summary>The lines written so far.</summary>
    private readonly ConcurrentQueue<string> _lines = new();

    /// <summary>Starts capturing.</summary>
    /// <param name="level">The lowest level that is written.</param>
    public CapturedLog(LogLevel level = LogLevel.Info) => GameLog.Configure(level, this);

    /// <summary>The lines written so far, oldest first.</summary>
    public IReadOnlyList<string> Lines => [.. _lines];

    /// <summary>Keeps one line.</summary>
    /// <param name="level">The level.</param>
    /// <param name="line">The line.</param>
    public void Write(LogLevel level, string line) => _lines.Enqueue(line);

    /// <summary>Puts the logger back to writing nothing.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);
}
