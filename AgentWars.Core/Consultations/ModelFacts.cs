using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>What a consultation needs to know about the model it is about to call.</summary>
/// <remarks>
/// <para>Purpose: Carries the request profile and the two quirks that change how the prompt is written.</para>
/// <para>When to use: Returned by <see cref="IModelCalls.FactsOf"/> once at the start of each consultation.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Profile">What the model supports and what the seat chose.</param>
/// <param name="JoinSituation">Whether the model refused two user messages in a row before, so the opening is sent as one.</param>
/// <param name="StructuredOutputsRejected">Whether the model refused a structured answer before.</param>
public sealed record ModelFacts(RequestProfile Profile, bool JoinSituation, bool StructuredOutputsRejected);
