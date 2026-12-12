using AgentWars.Core.Logging;
using Godot;

namespace AgentWars.Godot;

/// <summary>The Godot client's log sink.</summary>
/// <remarks>
/// <para>Purpose: Sends errors to the engine's error output and everything else to its standard output, and is the only client file that calls <c>GD.Print</c> or <c>GD.PushError</c>.</para>
/// <para>When to use: Pass it to <see cref="GameLog.Configure"/> when the main scene starts.</para>
/// <para>Expected outcome: Each line shows in the editor's output panel and on the console of a headless run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GodotLogSink : ILogSink
{
    /// <summary>Writes one line with <c>GD.PushError</c> for errors and <c>GD.Print</c> otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the sink for the engine.</para>
    /// <para>When to use: Only <see cref="GameLog"/> calls it.</para>
    /// <para>Expected outcome: The line reaches the engine's output.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The severity of the line.</param>
    /// <param name="line">The formatted text.</param>
    public void Write(LogLevel level, string line)
    {
        if (level == LogLevel.Error)
        {
            GD.PushError(line);
        }
        else
        {
            GD.Print(line);
        }
    }
}
