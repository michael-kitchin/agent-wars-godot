namespace AgentWars.Core.Diplomacy;

/// <summary>What a match allows a commander to hold.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementLimits</c>: the cap of partners for each kind, and the kinds that keep one agreement per side.</para>
/// <para>When to use: When a reply is recorded.</para>
/// <para>Expected outcome: An immutable value, read once when a round is stored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Caps">The most partners for each kind.</param>
/// <param name="OnePerSideKinds">The kinds in which a newer agreement with a side replaces the older.</param>
public sealed record AgreementLimitSet(AgreementCaps Caps, IReadOnlySet<AgreementKind> OnePerSideKinds);
