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
    Auto,

    /// <summary>The model must not call a tool.</summary>
    None,

    /// <summary>The model must call a tool.</summary>
    Required,
}
