namespace AgentWars.Core.Diplomacy;

/// <summary>What an update of an agreement did.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementUpdateResult</c>.</para>
/// <para>When to use: From <see cref="AgreementRecords.Update"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Diplomacy">The diplomacy after the update. It is the same instance when nothing changed.</param>
/// <param name="Changed">Whether any field differed.</param>
/// <param name="PreviousStatus">The status before.</param>
/// <param name="Agreement">The agreement after.</param>
public sealed record AgreementUpdateResult(MatchDiplomacy Diplomacy, bool Changed, AgreementStatus PreviousStatus, SideAgreement Agreement);
