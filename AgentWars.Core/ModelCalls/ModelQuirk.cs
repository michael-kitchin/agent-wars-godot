namespace AgentWars.Core.ModelCalls;

/// <summary>A thing that the client has learned about one model.</summary>
/// <remarks>
/// <para>Purpose: Names what <see cref="ModelCapabilities"/> remembers, so a rejection is not tried again with the same model.</para>
/// <para>When to use: With <see cref="ModelCapabilities.Mark"/> and <see cref="ModelCapabilities.Has"/>.</para>
/// <para>Expected outcome: One of the five values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ModelQuirk
{
    /// <summary>The model rejected the response format.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a rejected send on every later call.</para>
    /// <para>When to use: Marked when the resend without the format succeeds.</para>
    /// <para>Expected outcome: Later bodies leave out the format and its plugin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StructuredOutputsRejected,

    /// <summary>The model rejected a <c>required</c> tool choice.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a rejected send on every later call.</para>
    /// <para>When to use: Marked when the resend with <c>auto</c> succeeds.</para>
    /// <para>Expected outcome: Later bodies send <c>auto</c> instead of <c>required</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RequiredToolChoiceRejected,

    /// <summary>The model rejected the cache mark.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a rejected send on every later call.</para>
    /// <para>When to use: Marked before the resend.</para>
    /// <para>Expected outcome: Later bodies send the system message as plain text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CacheBreakpointDropped,

    /// <summary>The model rejected two user messages in a row.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a rejected send on every later call.</para>
    /// <para>When to use: Marked before the resend.</para>
    /// <para>Expected outcome: Later bodies join the two opening user messages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SituationMessagesJoined,

    /// <summary>The notice that the model cannot call tools was shown.</summary>
    /// <remarks>
    /// <para>Purpose: The player needs to read the notice only once.</para>
    /// <para>When to use: Marked by <see cref="ModelCapabilities.RecordNoToolCallingNotice"/>.</para>
    /// <para>Expected outcome: Later calls give no notice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoToolCallingNoticeGiven,
}
