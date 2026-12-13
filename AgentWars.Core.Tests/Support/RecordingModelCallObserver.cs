using System.Collections.Concurrent;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.Support;

/// <summary>An <see cref="IModelCallObserver"/> that keeps everything it is told.</summary>
/// <remarks>
/// <para>Purpose: Lets tests check the attempts, fallbacks and lines of a call.</para>
/// <para>When to use: Pass it in a call or request.</para>
/// <para>Expected outcome: The lists hold the events in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordingModelCallObserver : IModelCallObserver
{
    /// <summary>The attempts, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The transport reports from a pool thread.</para>
    /// <para>When to use: By <see cref="Attempts"/>.</para>
    /// <para>Expected outcome: Only grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentQueue<ModelCallAttempt> _attempts = new();

    /// <summary>The fallbacks, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The transport reports from a pool thread.</para>
    /// <para>When to use: By <see cref="Fallbacks"/>.</para>
    /// <para>Expected outcome: Only grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentQueue<ModelCallFallback> _fallbacks = new();

    /// <summary>The lines, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The transport reports from a pool thread.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: Only grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentQueue<(string Line, bool IsError)> _lines = new();

    /// <summary>The attempts that were reported.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a stable copy.</para>
    /// <para>When to use: After a call.</para>
    /// <para>Expected outcome: Oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<ModelCallAttempt> Attempts => [.. _attempts];

    /// <summary>The fallbacks that were reported.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a stable copy.</para>
    /// <para>When to use: After a call.</para>
    /// <para>Expected outcome: Oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<ModelCallFallback> Fallbacks => [.. _fallbacks];

    /// <summary>The lines that were written, with their error flags.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a stable copy.</para>
    /// <para>When to use: When a test checks the error flags.</para>
    /// <para>Expected outcome: Oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<(string Line, bool IsError)> Lines => [.. _lines];

    /// <summary>The text of the lines only.</summary>
    /// <remarks>
    /// <para>Purpose: Most tests look only at the text.</para>
    /// <para>When to use: After a call.</para>
    /// <para>Expected outcome: Oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<string> LineTexts => [.. _lines.Select(l => l.Line)];

    /// <summary>Keeps an attempt.</summary>
    /// <remarks>
    /// <para>Purpose: Records the event.</para>
    /// <para>When to use: Called by the code under test.</para>
    /// <para>Expected outcome: The attempt is in <see cref="Attempts"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attempt">The attempt.</param>
    public void AttemptFinished(ModelCallAttempt attempt) => _attempts.Enqueue(attempt);

    /// <summary>Keeps a fallback.</summary>
    /// <remarks>
    /// <para>Purpose: Records the event.</para>
    /// <para>When to use: Called by the code under test.</para>
    /// <para>Expected outcome: The fallback is in <see cref="Fallbacks"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fallback">The fallback.</param>
    public void FallbackUsed(ModelCallFallback fallback) => _fallbacks.Enqueue(fallback);

    /// <summary>Keeps a line.</summary>
    /// <remarks>
    /// <para>Purpose: Records the event.</para>
    /// <para>When to use: Called by the code under test.</para>
    /// <para>Expected outcome: The line is in <see cref="Lines"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="isError">Whether it reports a failure.</param>
    public void LineWritten(string line, bool isError) => _lines.Enqueue((line, isError));
}
