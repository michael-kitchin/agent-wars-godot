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
    Local,

    /// <summary>This process hosts the match, plays the first human seat itself, and accepts other clients over a socket.</summary>
    Host,

    /// <summary>This process joins a hosted match as one scripted player over a socket.</summary>
    Join,
}
