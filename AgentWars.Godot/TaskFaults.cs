namespace AgentWars.Godot;

/// <summary>Reads the fault out of a task that did not finish well.</summary>
/// <remarks>
/// <para>Purpose: A background load that fails wraps its exception in an aggregate. The screens that log such a failure all want the inner exception, or its type name, and write it the same way.</para>
/// <para>When to use: In a continuation that logs a faulted or canceled task.</para>
/// <para>Expected outcome: The first exception under the aggregate, or a fallback when the task holds none because it was canceled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TaskFaults
{
    /// <summary>Gives the type name of the exception a task holds.</summary>
    /// <remarks>
    /// <para>Purpose: A log line that names the kind of failure and never the text of its message, which may hold a path.</para>
    /// <para>When to use: In an Info line about a task that did not finish.</para>
    /// <para>Expected outcome: The type name of the base exception, or <paramref name="fallback"/> when the task has no exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="task">The finished task.</param>
    /// <param name="fallback">What to give when the task holds no exception, such as "canceled".</param>
    public static string NameOf(Task task, string fallback) => task.Exception?.GetBaseException().GetType().Name ?? fallback;

    /// <summary>Gives the exception a task holds, or a new one with a message.</summary>
    /// <remarks>
    /// <para>Purpose: A log call that needs an exception object even when the task was canceled.</para>
    /// <para>When to use: In an Error line about a task that did not finish.</para>
    /// <para>Expected outcome: The base exception, or an <see cref="InvalidOperationException"/> with <paramref name="message"/> when the task holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="task">The finished task.</param>
    /// <param name="message">The message of the stand-in exception.</param>
    public static Exception CauseOf(Task task, string message) => task.Exception?.GetBaseException() ?? new InvalidOperationException(message);
}
