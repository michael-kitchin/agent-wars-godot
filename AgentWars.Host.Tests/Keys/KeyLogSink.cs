using System.Collections.Concurrent;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Tests.Keys;

/// <summary>Captures the log lines of a key test.</summary>
/// <remarks>
/// <para>Purpose: The tests prove that no line holds a key, a path or an exception message.</para>
/// <para>When to use: Given to <see cref="GameLog.Configure"/> at the finest level.</para>
/// <para>Expected outcome: Every line written since it was made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class KeyLogSink : ILogSink
{
    /// <summary>The captured lines.</summary>
    /// <remarks>
    /// <para>Purpose: The logger may write from several threads.</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Lines"/>.</para>
    /// <para>Expected outcome: Only grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentQueue<string> _lines = new();

    /// <summary>The lines in order.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a stable copy.</para>
    /// <para>When to use: After the calls.</para>
    /// <para>Expected outcome: Oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<string> Lines => [.. _lines];

    /// <summary>Keeps a line.</summary>
    /// <remarks>
    /// <para>Purpose: Called by the logger.</para>
    /// <para>When to use: Called by the logger.</para>
    /// <para>Expected outcome: The line is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level.</param>
    /// <param name="line">The text.</param>
    public void Write(LogLevel level, string line) => _lines.Enqueue(line);
}
