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
    /// <remarks>
    /// <para>Purpose: Keeps frequent reads out of a debug log.</para>
    /// <para>When to use: In methods that only read state.</para>
    /// <para>Expected outcome: Written only when the minimum is trace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Trace,

    /// <summary>One line for each public method call.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a reader follow which calls led to a problem.</para>
    /// <para>When to use: At the start of each public method.</para>
    /// <para>Expected outcome: Written when the minimum is debug or lower.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Debug,

    /// <summary>Notable events such as a seat going vacant or a match ending.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a person what happened without the detail of each call.</para>
    /// <para>When to use: For events a person running the program wants to see.</para>
    /// <para>Expected outcome: Written when the minimum is info or lower, which is the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Info,

    /// <summary>A caught exception or a failure the program survived.</summary>
    /// <remarks>
    /// <para>Purpose: Marks lines that need attention, which sinks send to an error output.</para>
    /// <para>When to use: In each <c>catch</c> block, through <see cref="GameLog.Error"/>.</para>
    /// <para>Expected outcome: Always written when a sink is set, with the exception text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Error,
}
