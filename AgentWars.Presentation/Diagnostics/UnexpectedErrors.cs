namespace AgentWars.Presentation.Diagnostics;

/// <summary>Counts the errors that nothing handled, and hands out the one notice.</summary>
/// <remarks>
/// <para>Purpose: The engine reports a script error from any thread. The count is kept for the notice, which shows once per run.</para>
/// <para>When to use: The engine logger reports to it, and the notice takes from it.</para>
/// <para>Expected outcome: Safe on every thread. <see cref="TakeNotice"/> returns true once in the object's life.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnexpectedErrors
{
    /// <summary>The number of errors reported.</summary>
    private int _count;

    /// <summary>1 once the notice has been handed out.</summary>
    private int _noticeTaken;

    /// <summary>How many unexpected errors have been reported.</summary>
    public int Count => Volatile.Read(ref _count);

    /// <summary>Adds one error.</summary>
    /// <remarks>
    /// <para>Purpose: Records that something unexpected happened.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: <see cref="Count"/> grows by one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Report() => Interlocked.Increment(ref _count);

    /// <summary>Tells whether the notice should show now.</summary>
    /// <remarks>
    /// <para>Purpose: The player sees one notice for a run, however many errors follow.</para>
    /// <para>When to use: Each frame, while the notice is hidden.</para>
    /// <para>Expected outcome: True on the first call after an error was reported, false before that, and false on every call after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>True exactly once.</returns>
    public bool TakeNotice() => Count > 0 && Interlocked.CompareExchange(ref _noticeTaken, 1, 0) == 0;
}
