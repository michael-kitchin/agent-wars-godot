using System.Collections.Immutable;
using AgentWars.Core.Battles.Briefing;

namespace AgentWars.Core.Consultations;

/// <summary>The settings that shape one consultation's prompt.</summary>
/// <remarks>
/// <para>Purpose: Holds what the reference reads from the request profile and the commander's tool groups: which groups are on, whether the briefing is precomputed, whether the answer is held to a JSON schema, and whether the two user messages are joined.</para>
/// <para>When to use: Passed to <see cref="ConsultPrompt"/> once for each consultation.</para>
/// <para>Expected outcome: A value with the reference's defaults: every group on, precomputation on, no schema and two separate user messages.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="EnabledGroups">The enabled tool group IDs, or null for every group.</param>
/// <param name="UsePrecomputation">Whether the briefing carries the assessments.</param>
/// <param name="StructuredOutputs">Whether the model is held to a JSON schema.</param>
/// <param name="JoinSituation">Whether the lead-in and the situation are one message.</param>
/// <param name="ToolCalling">Whether the model can call tools. When it cannot, no tool is listed and every tool group is off.</param>
/// <param name="Messages">Whether talk between sides is in play at all. It stands for the reference's environment flag that turns every talk off, which golden data and tests use. When it is false the mode is off, agreements are not in play, and no text or section about messages appears, whatever the match options say. The runner never sets it.</param>
public sealed record ConsultSettings(ImmutableArray<string>? EnabledGroups = null, bool UsePrecomputation = true, bool StructuredOutputs = false, bool JoinSituation = false, bool ToolCalling = true, bool Messages = true, BattleConsultInput? Battle = null)
{
    /// <summary>The tool rounds a consultation may use.</summary>
    public const int MaxToolRounds = 20;
}
