using Godot;

namespace HexToy.Client;

/// <summary>The toy's only output point, standing in for the port's logger.</summary>
/// <remarks>
/// <para>Purpose: Keeps every Godot print and error call in one file so the rest of the client stays quiet.</para>
/// <para>When to use: Call it for every message the load check or a person should see.</para>
/// <para>Expected outcome: Info lines go to standard output and errors go to Godot's error stream.</para>
/// </remarks>
public static class ToyLog
{
    /// <summary>Prints one informational line.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the load check and the two-copy check text to search for.</para>
    /// <para>When to use: For milestones such as readiness, not for per-frame detail.</para>
    /// <para>Expected outcome: The message appears on standard output.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The message is null.</exception>
    public static void Info(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        GD.Print(message);
    }

    /// <summary>Reports a caught exception with its full text.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a failure visible to Godot's error stream so the load check fails on it.</para>
    /// <para>When to use: In every catch block that does not rethrow.</para>
    /// <para>Expected outcome: One error entry holding the message and the exception's full text, stack trace included.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The message or the exception is null.</exception>
    public static void Error(string message, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(exception);
        GD.PushError($"{message}: {exception}");
    }
}
