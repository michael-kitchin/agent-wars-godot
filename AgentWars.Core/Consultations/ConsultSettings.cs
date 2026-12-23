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
public sealed record ConsultSettings
{
    /// <summary>The enabled tool group IDs, or null for every group.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the enabled tool group IDs, or null for every group.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSettings"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string>? EnabledGroups { get; init; }

    /// <summary>Whether the briefing carries the assessments.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the briefing carries the assessments.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSettings"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool UsePrecomputation { get; init; } = true;

    /// <summary>Whether the model is held to a JSON schema.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the model is held to a JSON schema.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSettings"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool StructuredOutputs { get; init; }

    /// <summary>Whether the lead-in and the situation are one message.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the lead-in and the situation are one message.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSettings"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool JoinSituation { get; init; }

    /// <summary>Whether the model can call tools. When it cannot, no tool is listed and every tool group is off.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the model can call tools. When it cannot, no tool is listed and every tool group is off.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSettings"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ToolCalling { get; init; } = true;

    /// <summary>Whether talk between sides is in play at all. It stands for the reference's environment flag that turns every talk off, which golden data and tests use. When it is false the mode is off, agreements are not in play, and no text or section about messages appears, whatever the match options say. The runner never sets it.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether talk between sides is in play at all. It stands for the reference's environment flag that turns every talk off, which golden data and tests use. When it is false the mode is off, agreements are not in play, and no text or section about messages appears, whatever the match options say. The runner never sets it.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSettings"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Messages { get; init; } = true;

    /// <summary>The battle.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the battle.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSettings"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleConsultInput? Battle { get; init; }

    /// <summary>The tool rounds a consultation may use.</summary>
    public const int MaxToolRounds = 20;
}
