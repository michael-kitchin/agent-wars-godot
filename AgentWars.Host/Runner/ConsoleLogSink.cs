using AgentWars.Core.Logging;

namespace AgentWars.Host.Runner;

/// <summary>The console program's log sink.</summary>
/// <remarks>
/// <para>Purpose: Sends errors to standard error and everything else to standard output, and is the only host file that writes to the console.</para>
/// <para>When to use: Pass it to <see cref="GameLog.Configure"/> at program start.</para>
/// <para>Expected outcome: Each line appears on its own line, whole, even when several threads log at once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsoleLogSink : ILogSink
{
    /// <summary>Held while a line is written so lines from different threads never interleave.</summary>
    /// <remarks>
    /// <para>Purpose: Standard output and standard error often share one window, so one lock covers both.</para>
    /// <para>When to use: Around every write in <see cref="Write"/>.</para>
    /// <para>Expected outcome: Static, so it also covers two sinks in one process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Lock WriteLock = new();

    /// <summary>Writes one line to standard error for errors and to standard output otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the sink for the console.</para>
    /// <para>When to use: Only <see cref="GameLog"/> calls it.</para>
    /// <para>Expected outcome: The line is written with a trailing newline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The severity of the line.</param>
    /// <param name="line">The formatted text.</param>
    public void Write(LogLevel level, string line)
    {
        lock (WriteLock)
        {
            (level == LogLevel.Error ? Console.Error : Console.Out).Write(line + "\n");
        }
    }
}
