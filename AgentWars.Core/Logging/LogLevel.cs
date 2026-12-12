namespace AgentWars.Core.Logging;

/// <summary>The severity of one log line, from most detailed to most serious.</summary>
/// <remarks>
/// <para>Purpose: Lets a program choose how much of the log it wants to see.</para>
/// <para>When to use: Pass one to <see cref="GameLog.Configure"/> as the minimum, or read one in a sink.</para>
/// <para>Expected outcome: Levels compare in the order they are declared, so a higher value is more serious.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LogLevel
{
    /// <summary>Getter-style reads and other very frequent detail.</summary>
    Trace,

    /// <summary>One line for each public method call.</summary>
    Debug,

    /// <summary>Notable events such as a seat going vacant or a match ending.</summary>
    Info,

    /// <summary>A caught exception or a failure the program survived.</summary>
    Error,
}
