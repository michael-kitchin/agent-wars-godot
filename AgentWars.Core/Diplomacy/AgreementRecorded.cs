namespace AgentWars.Core.Diplomacy;

/// <summary>One change of an agreement that a reply made.</summary>
/// <remarks>
/// <para>Purpose: Ports the argument of <c>recordSideAgreementRecorded</c>, which the match recording will take from the result.</para>
/// <para>When to use: From <see cref="AgreementRecording.Record"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Agreement">The agreement after the change.</param>
/// <param name="PreviousStatus">The status before, or null for a new agreement.</param>
public sealed record AgreementRecorded(SideAgreement Agreement, AgreementStatus? PreviousStatus);
