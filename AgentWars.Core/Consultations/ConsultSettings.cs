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
    /// <summary>The IDs of the commander's enabled tool groups, or null when every group is on.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which tools are listed in the prompt and which sections, such as orders, the briefing carries.</para>
    /// <para>When to use: Set by the host's commander roster when a seat's tool groups change; read by <see cref="ConsultPrompt"/>, <see cref="AgentWars.Core.Battles.Briefing.BattleConsultPrompt"/> and <see cref="ConsultOpening"/>.</para>
    /// <para>Expected outcome: Null means every group; an empty list means none, so no tool is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string>? EnabledGroups { get; init; }

    /// <summary>Whether the strategic briefing carries the precomputed assessments.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the briefing includes the assessments and whether they count as uses of the precomputation group.</para>
    /// <para>When to use: Set by the host's commander roster from the precomputation group, and turned off by <see cref="AgentWars.Core.Commanders.ModelCommander"/> for a battle; read by <see cref="ConsultPrompt"/> and <see cref="Consultation"/>.</para>
    /// <para>Expected outcome: True by default, as in the reference; false leaves the assessments out of the briefing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool UsePrecomputation { get; init; } = true;

    /// <summary>Whether the model's answer is held to a JSON schema.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the system prompt leaves out the header that a free-text answer starts with.</para>
    /// <para>When to use: Set by <see cref="Consultation"/> from the model's request profile, false when the model rejected a schema before; read by <see cref="ConsultPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleConsultPrompt"/>.</para>
    /// <para>Expected outcome: False by default, so the answer is free text with a header.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool StructuredOutputs { get; init; }

    /// <summary>Whether the lead-in and the situation are sent as one user message.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a model that refused two user messages in a row get the opening as one message.</para>
    /// <para>When to use: Set by <see cref="Consultation"/> from <see cref="ModelFacts.JoinSituation"/>; read by <see cref="ConsultPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleConsultPrompt"/>.</para>
    /// <para>Expected outcome: False by default, which sends the lead-in and the situation as two messages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool JoinSituation { get; init; }

    /// <summary>Whether the model can call tools.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether any tool is listed; when the model cannot call tools, no tool is listed and every tool group is off.</para>
    /// <para>When to use: Set by <see cref="Consultation"/> from the model's request profile; read by <see cref="ConsultPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleConsultPrompt"/>.</para>
    /// <para>Expected outcome: True by default; false gives an empty tool list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ToolCalling { get; init; } = true;

    /// <summary>Whether talk between sides is in play at all.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for the reference's environment flag that turns every talk off, which golden data and tests use.</para>
    /// <para>When to use: Set only by tests and golden-data runs, never by the runner; read by <see cref="ConsultPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleConsultPrompt"/> when they build the system prompt and the side sections.</para>
    /// <para>Expected outcome: True by default. False turns the talk mode off, takes agreements out of play and leaves out every text and section about messages, whatever the match options say.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Messages { get; init; } = true;

    /// <summary>The battle that this consultation plans for, or null for a strategic consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the battle prompt the facts that it needs beside the workspace.</para>
    /// <para>When to use: Set by <see cref="AgentWars.Core.Commanders.ModelCommander"/> for a battle consultation; read by <see cref="AgentWars.Core.Battles.Briefing.BattleConsultPrompt"/>.</para>
    /// <para>Expected outcome: Null outside a battle, and the battle prompt then uses <see cref="BattleConsultInput.None"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleConsultInput? Battle { get; init; }

    /// <summary>The tool rounds a consultation may use.</summary>
    public const int MaxToolRounds = 20;
}
