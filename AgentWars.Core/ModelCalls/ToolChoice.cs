namespace AgentWars.Core.ModelCalls;

/// <summary>How a request asks the model to use its tools.</summary>
/// <remarks>
/// <para>Purpose: A request names its tool choice itself. The reference sends automatic in tool rounds and none in its final and repair calls, so the model's profile cannot supply the value.</para>
/// <para>When to use: In <see cref="ChatRequest.ToolChoice"/>.</para>
/// <para>Expected outcome: Sent as <c>auto</c>, <c>none</c> or <c>required</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ToolChoice
{
    /// <summary>The model decides whether to call a tool.</summary>
    /// <remarks>
    /// <para>Purpose: The normal tool round.</para>
    /// <para>When to use: While the model may still ask for facts.</para>
    /// <para>Expected outcome: Sent as <c>auto</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Auto,

    /// <summary>The model must not call a tool.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the tool rounds.</para>
    /// <para>When to use: In the final and repair calls.</para>
    /// <para>Expected outcome: Sent as <c>none</c>, with or without tools in the request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    None,

    /// <summary>The model must call a tool.</summary>
    /// <remarks>
    /// <para>Purpose: Forces an answer in the form of a tool call.</para>
    /// <para>When to use: When text alone is of no use.</para>
    /// <para>Expected outcome: Sent as <c>required</c>, or as <c>auto</c> to a model that rejected it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Required,
}
