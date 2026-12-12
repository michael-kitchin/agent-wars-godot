namespace AgentWars.Host.Runner;

/// <summary>How the console program plays a match.</summary>
/// <remarks>
/// <para>Purpose: Names the program's modes, which are the first command-line argument.</para>
/// <para>When to use: Read from <see cref="RunnerOptions.Mode"/>.</para>
/// <para>Expected outcome: One mode for each run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RunnerMode
{
    /// <summary>The host and every human seat's scripted player run in this process.</summary>
    /// <remarks>
    /// <para>Purpose: Plays a match with no sockets.</para>
    /// <para>When to use: Chosen with <c>local</c>.</para>
    /// <para>Expected outcome: The match needs no joiner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Local,

    /// <summary>This process hosts the match, plays the first human seat itself, and accepts other clients over a socket.</summary>
    /// <remarks>
    /// <para>Purpose: Lets other processes on this machine take the remaining human seats.</para>
    /// <para>When to use: Chosen with <c>host</c>.</para>
    /// <para>Expected outcome: The first turn waits until a joiner has claimed each other human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Host,

    /// <summary>This process joins a hosted match as one scripted player over a socket.</summary>
    /// <remarks>
    /// <para>Purpose: Is the client side of a match that another process hosts.</para>
    /// <para>When to use: Chosen with <c>join</c>, with <c>--seat</c> naming the seat.</para>
    /// <para>Expected outcome: The program plays that one seat and ends with the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Join,
}
