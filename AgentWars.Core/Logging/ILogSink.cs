namespace AgentWars.Core.Logging;

/// <summary>The one place a program turns finished log lines into output.</summary>
/// <remarks>
/// <para>Contract: <see cref="Write"/> may be called from any thread at any time, so an implementation must be thread-safe and must not throw.</para>
/// <para>When to use: Implement it once for each program, such as a console or the Godot output panel.</para>
/// <para>Expected outcome: Each call writes one line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface ILogSink
{
    /// <summary>Writes one finished line at the given level.</summary>
    /// <remarks>
    /// <para>Contract: The line is already formatted and carries any exception text, and the level has already passed the minimum.</para>
    /// <para>When to use: Only <see cref="GameLog"/> calls it.</para>
    /// <para>Expected outcome: The line reaches the sink's output.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The severity of the line.</param>
    /// <param name="line">The formatted text, with no trailing newline.</param>
    void Write(LogLevel level, string line);
}
