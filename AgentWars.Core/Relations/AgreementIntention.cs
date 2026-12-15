using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Relations;

/// <summary>What a commander meant to do with an agreement, and why.</summary>
/// <remarks>
/// <para>Purpose: Keeps the intent and its reason together in one version of an agreement.</para>
/// <para>When to use: Part of <see cref="AgreementVersion"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Intent">The commander's intent.</param>
/// <param name="Reason">The reason it gave.</param>
public sealed record AgreementIntention(AgreementIntent Intent, string Reason);
