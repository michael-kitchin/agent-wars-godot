namespace AgentWars.Core.Consultations;

/// <summary>Hears what a commander's consultations write and spend.</summary>
/// <remarks>
/// <para>Purpose: The host's status and activity log need the lines, the costs and the tool uses of the calls, which the consultation would otherwise only log. It never receives a prompt, a reply, a message or a key.</para>
/// <para>When to use: Pass one to <see cref="Commanders.ModelCommander"/>. It is null in every use that does not report.</para>
/// <para>Expected outcome: Each member is called from the thread that runs the consultation, so an implementation must be thread safe and must not block.</para>
/// <para>Exceptions: None. An implementation must not throw.</para>
/// </remarks>
public interface IConsultWatcher
{
    /// <summary>One line of the activity log.</summary>
    /// <remarks>
    /// <para>Purpose: Retries, time-outs, the tool-round limit, credits and the summary of a finished plan.</para>
    /// <para>When to use: Called as the line is written.</para>
    /// <para>Expected outcome: The line holds counts and fixed sentences only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The text, already free of any key.</param>
    /// <param name="isError">Whether it is an error line.</param>
    void LineWritten(string line, bool isError);

    /// <summary>A model call has finished.</summary>
    /// <remarks>
    /// <para>Purpose: Adds its cost to the seat's total, whether the consultation later finishes, fails or is cancelled.</para>
    /// <para>When to use: Called after each answered call, for a consultation or a talk.</para>
    /// <para>Expected outcome: The cost is null when the provider did not report one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cost">The cost in US dollars, or null.</param>
    void CallFinished(double? cost);

    /// <summary>A tool of a group was used.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the tool uses by group, as the Commander tab shows them.</para>
    /// <para>When to use: Called for each enabled tool call that ran.</para>
    /// <para>Expected outcome: The id is one of the groups of the tool registry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groupId">The group of the tool.</param>
    void ToolUsed(string groupId);
}
