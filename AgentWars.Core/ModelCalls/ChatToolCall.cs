namespace AgentWars.Core.ModelCalls;

/// <summary>One tool call that a model asked for.</summary>
/// <remarks>
/// <para>Purpose: Carries the call from the reply to the AI commander, which runs it.</para>
/// <para>When to use: Read from <see cref="ChatCompletion.ToolCalls"/>.</para>
/// <para>Expected outcome: An immutable record. The arguments stay as JSON text, because a model may send text that is not valid JSON.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The ID that the answer must name.</param>
/// <param name="Name">The tool's name.</param>
/// <param name="ArgumentsJson">The arguments as the model wrote them.</param>
public sealed record ChatToolCall(string Id, string Name, string ArgumentsJson);
