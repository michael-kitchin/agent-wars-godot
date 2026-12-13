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
    StructuredOutputsRejected,

    /// <summary>The model rejected a <c>required</c> tool choice.</summary>
    RequiredToolChoiceRejected,

    /// <summary>The model rejected the cache mark.</summary>
    CacheBreakpointDropped,

    /// <summary>The model rejected two user messages in a row.</summary>
    SituationMessagesJoined,

    /// <summary>The notice that the model cannot call tools was shown.</summary>
    NoToolCallingNoticeGiven,
}
