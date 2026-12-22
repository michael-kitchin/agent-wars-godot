using AgentWars.Core.Logging;

namespace AgentWars.Host.Runner;

/// <summary>The sink of the host program's log: the console, and a file when there is one.</summary>
/// <remarks>
/// <para>Purpose: Gives every line the time of day and hides the home folder, as the client's log does, and writes the same text to the console and to the file.</para>
/// <para>When to use: Set by <see cref="HostDiagnostics"/>.</para>
/// <para>Expected outcome: One stamped, redacted line for each call. A file that stops working is left out with one line on the console only, and the console goes on. A file that the program closed on purpose, with a late line still on its way from another thread, gives no such line. It never calls <see cref="GameLog"/>, because that would call it again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="console">Where the console part goes.</param>
/// <param name="file">The log file, or null for the console only.</param>
/// <param name="home">The home folder, or null to hide nothing.</param>
/// <param name="ignoreCase">True on Windows, where folder names ignore case.</param>
public sealed class HostLogSink(ILogSink console, HostLogFile? file, string? home, bool ignoreCase) : ILogSink
{
    /// <summary>Whether the notice that the file stopped was written.</summary>
    private int _noticed;

    /// <summary>Writes one line.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the sink.</para>
    /// <para>When to use: Only <see cref="GameLog"/> calls it.</para>
    /// <para>Expected outcome: The line reaches the console and the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The severity of the line.</param>
    /// <param name="line">The formatted text.</param>
    public void Write(LogLevel level, string line)
    {
        string text = LogLines.Stamp(DateTimeOffset.Now, LogLines.Redact(line, home, ignoreCase));
        console.Write(level, text);
        if (file is not null && !file.TryWrite(text) && !file.WasClosed && Interlocked.Exchange(ref _noticed, 1) == 0)
        {
            console.Write(LogLevel.Info, LogLines.Stamp(DateTimeOffset.Now, "The log file could not be written, so the log goes to the console only"));
        }
    }
}
