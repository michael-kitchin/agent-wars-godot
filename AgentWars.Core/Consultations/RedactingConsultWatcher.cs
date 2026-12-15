using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>A watcher that takes the key out of every line before it passes the line on.</summary>
/// <remarks>
/// <para>Purpose: A line may repeat text from a provider's error, and no line may hold a key, whoever wrote it.</para>
/// <para>When to use: Made by <see cref="Consultation"/> around the host's watcher.</para>
/// <para>Expected outcome: Every line is redacted at the source, as the transport does.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="key">The seat's key.</param>
/// <param name="inner">The watcher behind it.</param>
internal sealed class RedactingConsultWatcher(ApiKey key, IConsultWatcher inner) : IConsultWatcher
{
    /// <summary>Passes a line on, redacted.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps keys out of lines.</para>
    /// <para>When to use: Through <see cref="IConsultWatcher"/>.</para>
    /// <para>Expected outcome: The inner watcher hears the line without the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="isError">Whether it is an error line.</param>
    public void LineWritten(string line, bool isError) => inner.LineWritten(key.Redact(line), isError);

    /// <summary>Passes a cost on.</summary>
    /// <remarks>
    /// <para>Purpose: Forwards the call.</para>
    /// <para>When to use: Through <see cref="IConsultWatcher"/>.</para>
    /// <para>Expected outcome: The inner watcher hears it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cost">The cost.</param>
    public void CallFinished(double? cost) => inner.CallFinished(cost);

    /// <summary>Passes a tool use on.</summary>
    /// <remarks>
    /// <para>Purpose: Forwards the call.</para>
    /// <para>When to use: Through <see cref="IConsultWatcher"/>.</para>
    /// <para>Expected outcome: The inner watcher hears it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groupId">The group.</param>
    public void ToolUsed(string groupId) => inner.ToolUsed(groupId);
}
