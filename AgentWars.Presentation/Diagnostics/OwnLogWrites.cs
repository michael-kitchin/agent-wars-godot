namespace AgentWars.Presentation.Diagnostics;

/// <summary>Marks the log writes that the client's own sink makes on this thread.</summary>
/// <remarks>
/// <para>Purpose: The client's sink wraps its own engine writes in it, so that the engine logger can tell them apart from an error that nobody handled.</para>
/// <para>When to use: Call <see cref="Begin"/> before the write and <see cref="End"/> in a finally block.</para>
/// <para>Expected outcome: <see cref="IsActive"/> is true on this thread between the two calls only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OwnLogWrites
{
    /// <summary>How many writes are open on this thread.</summary>
    [ThreadStatic]
    private static int _depth;

    /// <summary>True while a write is open on this thread.</summary>
    public static bool IsActive => _depth > 0;

    /// <summary>Opens a write.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the mark.</para>
    /// <para>When to use: Just before the sink calls the engine.</para>
    /// <para>Expected outcome: <see cref="IsActive"/> is true on this thread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static void Begin() => _depth++;

    /// <summary>Closes a write.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the mark.</para>
    /// <para>When to use: In a finally block after <see cref="Begin"/>.</para>
    /// <para>Expected outcome: One write fewer is open. It never goes below none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static void End()
    {
        if (_depth > 0)
        {
            _depth--;
        }
    }
}
