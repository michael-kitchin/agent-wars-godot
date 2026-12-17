using AgentWars.Core.Logging;
using AgentWars.Presentation.Diagnostics;
using Godot;

namespace AgentWars.Godot;

/// <summary>The Godot client's log sink.</summary>
/// <remarks>
/// <para>Purpose: Sends errors to the engine's error output and everything else to its standard output, puts the local time in front of each line, shows the player's home folder as a tilde, and is the only client file that calls <c>GD.Print</c> or <c>GD.PushError</c>.</para>
/// <para>When to use: Pass it to <see cref="GameLog.Configure"/> when the main scene starts.</para>
/// <para>Expected outcome: Each line shows in the editor's output panel and on the console of a headless run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GodotLogSink : ILogSink
{
    /// <summary>The player's home folder, or null.</summary>
    private readonly string? _home;

    /// <summary>Whether folder names ignore case on this system.</summary>
    private readonly bool _ignoreCase;

    /// <summary>Makes a sink that hides one home folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the player's user name out of the log.</para>
    /// <para>When to use: When the client starts.</para>
    /// <para>Expected outcome: A sink that replaces the home folder with a tilde in every line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="home">The home folder, or null to hide nothing.</param>
    /// <param name="ignoreCase">True on Windows, where folder names ignore case.</param>
    public GodotLogSink(string? home, bool ignoreCase)
    {
        _home = home;
        _ignoreCase = ignoreCase;
    }

    /// <summary>Writes one line with <c>GD.PushError</c> for errors and <c>GD.Print</c> otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the sink for the engine.</para>
    /// <para>When to use: Only <see cref="GameLog"/> calls it.</para>
    /// <para>Expected outcome: The line reaches the engine's output. An error write is marked, so that the engine logger does not count the sink's own error as an unexpected one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The severity of the line.</param>
    /// <param name="line">The formatted text.</param>
    public void Write(LogLevel level, string line)
    {
        string text = LogLines.Stamp(DateTimeOffset.Now, LogLines.Redact(line, _home, _ignoreCase));
        if (level == LogLevel.Error)
        {
            OwnLogWrites.Begin();
            try
            {
                GD.PushError(text);
            }
            finally
            {
                OwnLogWrites.End();
            }
        }
        else
        {
            GD.Print(text);
        }
    }
}
