using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace AgentWars.Core.Logging;

/// <summary>Marks a fault as logged, so that each fault is written to the log with its stack once.</summary>
/// <remarks>
/// <para>Purpose: The first place that catches a fault logs it whole and marks it. Every outer layer that sees the marked fault writes a short line instead of a second stack, so a log that a player sends is easy to read. It also gives the text of a fault whose message can hold a path, as its type and stack only.</para>
/// <para>When to use: <see cref="Error"/> in the first catch of a fault. <see cref="IsMarked"/> in the layers above it. <see cref="Outline"/> for a fault of a file, a store or a build.</para>
/// <para>Expected outcome: A mark that survives wrapping, because the check follows inner exceptions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LoggedFaults
{
    /// <summary>The key of the mark in <see cref="Exception.Data"/>.</summary>
    private const string MarkKey = "AgentWars.Logged";

    /// <summary>The deepest chain of inner exceptions that is followed.</summary>
    private const int MaxDepth = 32;

    /// <summary>Marks the exception as logged.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the outer layers know that a stack has been written.</para>
    /// <para>When to use: After the fault was logged by other means. <see cref="Error"/> does both.</para>
    /// <para>Expected outcome: <see cref="IsMarked"/> is true for it, unless its data is read-only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The exception.</param>
    public static void Mark(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (!exception.Data.IsReadOnly)
        {
            exception.Data[MarkKey] = true;
        }
    }

    /// <summary>Says whether the exception, or one inside it, was marked.</summary>
    /// <remarks>
    /// <para>Purpose: An outer layer writes a short line for a fault that an inner layer logged.</para>
    /// <para>When to use: In a catch above the place that logs the fault.</para>
    /// <para>Expected outcome: True when the exception or an inner exception, also inside an aggregate, was marked. Only 32 levels are followed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The exception.</param>
    public static bool IsMarked(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return IsMarked(exception, 0);
    }

    /// <summary>Logs an error line with the exception and marks the exception.</summary>
    /// <remarks>
    /// <para>Purpose: The first place that catches a fault needs one line, not two.</para>
    /// <para>When to use: In place of <see cref="GameLog.Error(Exception, string, ReadOnlySpan{object})"/> where the fault is first caught.</para>
    /// <para>Expected outcome: The line holds the message and the exception's full text, and the exception is marked.</para>
    /// <para>Exceptions: <see cref="FormatException"/> when the line would be written and the format does not fit its arguments.</para>
    /// </remarks>
    /// <param name="exception">The exception that was caught.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">The values for the format string.</param>
    public static void Error(Exception exception, [StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args)
    {
        ArgumentNullException.ThrowIfNull(exception);
        GameLog.Error(exception, format, args);
        Mark(exception);
    }

    /// <summary>Gives the type and the stack of an exception and of its inner exceptions, with no message.</summary>
    /// <remarks>
    /// <para>Purpose: The message of an exception from a file, a store or the building of a match can hold a path that a player gave. The type and the stack are enough to find the cause.</para>
    /// <para>When to use: <c>GameLog.Error("... {0}", LoggedFaults.Outline(exception))</c>.</para>
    /// <para>Expected outcome: One block per exception, outermost first, joined by <c>\n</c>. Only 32 levels are followed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The exception.</param>
    public static string Outline(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var text = new StringBuilder();
        Exception? current = exception;
        for (int depth = 0; current is not null && depth < MaxDepth; depth++)
        {
            if (depth > 0)
            {
                text.Append('\n');
            }

            text.Append(current.GetType().FullName);
            if (current.StackTrace is { Length: > 0 } stack)
            {
                text.Append('\n').Append(stack.Replace("\r\n", "\n", StringComparison.Ordinal));
            }

            current = current.InnerException;
        }

        return text.ToString();
    }

    /// <summary>Follows the inner exceptions to a depth.</summary>
    /// <param name="exception">The exception.</param>
    /// <param name="depth">How many levels were followed.</param>
    private static bool IsMarked(Exception exception, int depth)
    {
        if (depth >= MaxDepth)
        {
            return false;
        }

        if (exception.Data.Contains(MarkKey))
        {
            return true;
        }

        if (exception is AggregateException aggregate)
        {
            foreach (Exception inner in aggregate.InnerExceptions)
            {
                if (IsMarked(inner, depth + 1))
                {
                    return true;
                }
            }
        }

        return exception.InnerException is { } next && IsMarked(next, depth + 1);
    }
}
